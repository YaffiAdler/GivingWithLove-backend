using System;
using System.Collections.Generic;

namespace Dal.Models;

public partial class Eichud
{
    public int EichudCode { get; set; }

    public string? Tohar { get; set; }

    public string? FamilyName { get; set; }

    public string? FirstName { get; set; }

    public string? Ending { get; set; }

    public string? FathersName { get; set; }

    public string? Shtibel { get; set; }

    public string? Street { get; set; }

    public string? House { get; set; }

    public string? City { get; set; }

    public int? ZipCode { get; set; }

    public string? HousePhone { get; set; }

    public string? CellPhone { get; set; }

    public string? Shver { get; set; }

    // The table is a local copy of an external registry; these columns are maintained by the sync only.
    public DateTime? SourceUpdatedAt { get; set; }

    public bool IsActiveInSource { get; set; } = true;

    // Hash of the source row, to detect changes without comparing every column.
    public string? SourceHash { get; set; }

    public virtual Volunteer? Volunteer { get; set; }

    public virtual ICollection<Volunteering> Volunteerings { get; set; } = new List<Volunteering>();
}
