namespace Dal.Abstractions
{
    // New data may not point to an item that was deactivated (for example a volunteering on an inactive project).
    // Mapped to 409 by the API. Existing data that already points to it is not affected.
    public class InactiveReferenceException : Exception
    {
        public InactiveReferenceException(string entityName, int id)
            : base($"{entityName} with id {id} is not active and cannot be used for new data.")
        {
            EntityName = entityName;
            Id = id;
        }

        public string EntityName { get; }

        public int Id { get; }
    }
}
