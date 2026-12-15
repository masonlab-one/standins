using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MasonLab.StandIns;

// The options type ValidateOnStart checks. It holds nothing; keeping it apart from StandInOptions lets IStandIns read the
// options in a strict environment without tripping the check.
#pragma warning disable S2094 // Deliberately empty: it only gives ValidateOnStart a type of its own.
internal sealed class StandInStartupCheck;
#pragma warning restore S2094
