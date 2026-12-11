using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Lets a test say by name which Features a Delivery holds. A name always has the same id, and the ids ascend in the
    /// order the names are first given.
    /// </summary>
    public sealed class NamedFeatures(params string[] names)
    {
        private readonly List<string> known = [.. names];

        public int IdOf(string name)
        {
            if (!known.Contains(name))
            {
                known.Add(name);
            }

            return known.IndexOf(name) + 1;
        }

        public Feature Named(string name) => new() { Id = IdOf(name), Name = name };

        public List<Feature> Named(IEnumerable<string> featureNames) => [.. featureNames.Select(Named)];

        public List<string> HeldBy(Delivery delivery) => [.. delivery.FeatureIds.Select(id => known[id - 1])];
    }
}
