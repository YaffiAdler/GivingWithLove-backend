namespace Dal.Seeding;

// A department (אגף) of the fake catalog with the projects under it.
internal sealed record DepartmentTemplate(string Name, IReadOnlyList<ProjectTemplate> Projects);
