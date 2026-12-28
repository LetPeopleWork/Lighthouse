namespace Lighthouse.Backend.Models
{
    public class CycleTimeDefinition
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string StartState { get; set; } = string.Empty;

        public string EndState { get; set; } = string.Empty;

        /// <summary>The definition a reader asks for by its number, or none: definitions are numbered from 1.</summary>
        public static int? NumberAskedFor(int? definitionId) => definitionId is > 0 ? definitionId : null;
    }
}
