namespace Dal.Seeding;

// A city of the fake data: its phone area code and the first zip code of an invented range.
internal sealed record CityInfo(string Name, string AreaCode, int ZipCodeBase);
