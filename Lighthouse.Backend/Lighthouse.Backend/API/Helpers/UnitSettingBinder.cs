using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>
    /// Binds the body of a route that serves every level as the settings of the level in the address, under the parameter
    /// name the old route of that level binds it under, so a body that cannot be read is refused with the same errors.
    /// </summary>
    public class UnitSettingBinder(IModelMetadataProvider metadataProvider, IModelBinderFactory binderFactory) : IModelBinder
    {
        public async Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var levelNumber = bindingContext.ActionContext.RouteData.Values.TryGetValue("levelId", out var routed) && int.TryParse(routed?.ToString(), out var number) ? number : (int?)null;
            var level = levelNumber is { } known ? LevelId.FromNumber(known) : (LevelId?)null;
            var (settingType, parameterName) = SettingOf(level);
            if (settingType is null || !await TheOrganisationHolds(level!.Value, bindingContext.HttpContext))
            {
                bindingContext.Result = ModelBindingResult.Failed();
                return;
            }

            var metadata = metadataProvider.GetMetadataForType(settingType);
            var bodyBinder = binderFactory.CreateBinder(new ModelBinderFactoryContext
            {
                Metadata = metadata,
                BindingInfo = new BindingInfo { BindingSource = BindingSource.Body, BinderModelName = parameterName },
                CacheToken = settingType,
            });

            bindingContext.HttpContext.Request.EnableBuffering();
            ModelBindingResult result;
            using (bindingContext.EnterNestedScope(metadata, parameterName, parameterName, null))
            {
                await bodyBinder.BindModelAsync(bindingContext);
                result = bindingContext.Result;
            }

            if (!result.IsModelSet && !bindingContext.ModelState.ContainsKey(parameterName))
            {
                bindingContext.ModelState.TryAddModelError(parameterName, $"The {parameterName} field is required.");
            }

            if (result.IsModelSet)
            {
                var request = bindingContext.HttpContext.Request;
                request.Body.Position = 0;
                using var document = await System.Text.Json.JsonDocument.ParseAsync(request.Body, cancellationToken: bindingContext.HttpContext.RequestAborted);
                request.Body.Position = 0;
                result = ModelBindingResult.Success(document.RootElement.Clone());
            }

            bindingContext.Result = result;
        }

        // A body for a level the organization does not hold is not read, so the address is answered as not found
        // rather than the body as invalid.
        private static Task<bool> TheOrganisationHolds(LevelId level, HttpContext httpContext)
            => level.IsUpper
                ? httpContext.RequestServices.GetService<IOrganisationStructureQuery>().HoldsTheUpperLevel(level, httpContext.RequestAborted)
                : Task.FromResult(true);

        private static (Type? SettingType, string ParameterName) SettingOf(LevelId? level)
        {
            if (level == LevelId.Team)
            {
                return (typeof(TeamSettingDto), "teamSetting");
            }

            return level is { IsUpper: true } ? (typeof(PortfolioSettingDto), "portfolioSetting") : (null, string.Empty);
        }
    }
}
