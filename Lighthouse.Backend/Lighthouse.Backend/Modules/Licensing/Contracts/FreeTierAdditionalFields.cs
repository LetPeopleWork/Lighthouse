namespace Lighthouse.Backend.Modules.Licensing.Contracts
{
    public static class FreeTierAdditionalFields
    {
        private const int Limit = 1;

        public static bool Allows(int ownFieldCount) => ownFieldCount <= Limit;
    }
}
