using FmTacticalAssistant.Core;
using static FmTacticalAssistant.Core.AttributeGroup;

namespace FmTacticalAssistant.Reader;

// FM27 relations, attribute offsets and RTTI class offsets adapted from FMSuperScout
// core/Fields.cs and core/MemScan.Win.cs (MIT). See licenses/FMSuperScout-MIT.txt.
internal static class Fm27Fields
{
    internal const int PersonUid = 0x0C;
    internal const int PlayerOffset = 0x288;
    internal const int PlayerCoachOffset = 0x380;
    internal const int ManagerOffset = 0x440;
    internal const int Contract = 0xA8;
    internal const int ContractTeam = 0x10;
    internal const int TeamClub = 0x30;
    internal const int TeamType = 0x28;
    internal const int TeamPlayers = 0x38;
    internal const int TeamManager = 0x80;
    internal const int ClubTeams = 0x18;
    internal const int ClubName = 0xC0;
    internal const int ClubShortName = 0xC8;
    internal const int FirstName = 0x50;
    internal const int LastName = 0x58;
    internal const int CommonName = 0x60;
    internal const int Positions = 0x150;
    internal const int Attributes = 0x15F;
    internal const int Ca = 0x264;
    internal const int Pa = 0x266;
    internal const int LeftFoot = 0x18;
    internal const int RightFoot = 0x19;

    internal static readonly string[] PositionKeys =
    [
        "GK", "SW", "DL", "DC", "DR", "DM", "ML", "MC", "MR", "AML", "AMC", "AMR", "ST", "WBL", "WBR"
    ];

    internal static readonly (string Key, int Offset, AttributeGroup Group)[] PlayerAttributes =
    [
        ("Crossing", 0x00, Technical), ("Dribbling", 0x01, Technical),
        ("Finishing", 0x02, Technical), ("Heading", 0x03, Technical),
        ("LongShots", 0x04, Technical), ("Marking", 0x05, Technical),
        ("OffTheBall", 0x06, Mental), ("Passing", 0x07, Technical),
        ("PenaltyTaking", 0x08, Technical), ("Tackling", 0x09, Technical),
        ("Vision", 0x0A, Mental), ("Handling", 0x0B, Goalkeeping),
        ("AerialReach", 0x0C, Goalkeeping), ("CommandOfArea", 0x0D, Goalkeeping),
        ("Communication", 0x0E, Goalkeeping), ("Kicking", 0x0F, Goalkeeping),
        ("Throwing", 0x10, Goalkeeping), ("Anticipation", 0x11, Mental),
        ("Decisions", 0x12, Mental), ("OneOnOnes", 0x13, Goalkeeping),
        ("Positioning", 0x14, Mental), ("Reflexes", 0x15, Goalkeeping),
        ("FirstTouch", 0x16, Technical), ("Technique", 0x17, Technical),
        ("Flair", 0x1A, Mental), ("Corners", 0x1B, Technical),
        ("Teamwork", 0x1C, Mental), ("WorkRate", 0x1D, Mental),
        ("LongThrows", 0x1E, Technical), ("Eccentricity", 0x1F, Goalkeeping),
        ("RushingOut", 0x20, Goalkeeping), ("Punching", 0x21, Goalkeeping),
        ("Acceleration", 0x22, Physical), ("FreeKicks", 0x23, Technical),
        ("Strength", 0x24, Physical), ("Stamina", 0x25, Physical),
        ("Pace", 0x26, Physical), ("JumpingReach", 0x27, Physical),
        ("Leadership", 0x28, Mental), ("Dirtiness", 0x29, Hidden),
        ("Balance", 0x2A, Physical), ("Bravery", 0x2B, Mental),
        ("Consistency", 0x2C, Hidden), ("Aggression", 0x2D, Mental),
        ("Agility", 0x2E, Physical), ("ImportantMatches", 0x2F, Hidden),
        ("InjuryProneness", 0x30, Hidden), ("Versatility", 0x31, Hidden),
        ("NaturalFitness", 0x32, Physical), ("Determination", 0x33, Mental),
        ("Composure", 0x34, Mental), ("Concentration", 0x35, Mental)
    ];

    internal static readonly string[] Personality =
    [
        "Adaptability", "Ambition", "Loyalty", "Pressure", "Professionalism", "Sportsmanship",
        "Temperament", "Controversy"
    ];
    internal const int PersonalityOffset = 0x70;
}
