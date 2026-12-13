namespace MasonLab.StandIns;

// One AddStandIn call; resolved into a StandIn once configuration can be read.
internal sealed record StandInRegistration(string Key, string Description, bool Allowed, string? OptOutKey, bool Forbidden = false);
