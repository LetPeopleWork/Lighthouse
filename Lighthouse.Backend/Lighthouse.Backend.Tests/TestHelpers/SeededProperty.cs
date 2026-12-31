namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Checks a rule on many made-up cases. The seeds are fixed, so every run sees the same cases. When a case breaks the
    /// rule, smaller versions of it are tried, and the smallest one that still breaks it is shown.
    /// </summary>
    public static class SeededProperty
    {
        public const int Cases = 200;

        private const int MostSteps = 1000;

        /// <param name="generate">Makes one case. The number of the case is its seed.</param>
        /// <param name="smaller">Cases a little smaller than the given one.</param>
        /// <param name="whatIsWrong">What breaks the rule, or nothing when it holds.</param>
        public static void Holds<T>(Func<Random, T> generate, Func<T, IEnumerable<T>> smaller, Func<T, string?> whatIsWrong)
        {
            for (var seed = 0; seed < Cases; seed++)
            {
                var made = generate(new Random(seed));
                if (whatIsWrong(made) is null)
                {
                    continue;
                }

                var smallest = Smallest(made, smaller, whatIsWrong);
                Assert.Fail($"Case {seed} of {Cases} breaks the rule: {whatIsWrong(smallest)}{Environment.NewLine}The smallest case found:{Environment.NewLine}{smallest}");
            }
        }

        private static T Smallest<T>(T broken, Func<T, IEnumerable<T>> smaller, Func<T, string?> whatIsWrong)
        {
            for (var step = 0; step < MostSteps; step++)
            {
                var next = smaller(broken).Where(candidate => whatIsWrong(candidate) is not null).Take(1).ToList();
                if (next.Count == 0)
                {
                    return broken;
                }

                broken = next[0];
            }

            return broken;
        }
    }
}
