namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>The sentences the Delivery routes answer with when the unit they were asked about is missing or lacks a source.</summary>
    public static class DeliveryUnitWords
    {
        public static string UnitNotFound(int upperUnitId) => $"Unit with ID {upperUnitId} not found";

        public static string SourceNotOffered(int upperUnitId, string sourceKey) =>
            $"Unit with ID {upperUnitId} offers no delivery source called '{sourceKey}'";
    }
}
