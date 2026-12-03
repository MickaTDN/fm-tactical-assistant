using System.Text;
using FmTacticalAssistant.Core;

namespace FmTacticalAssistant.Desktop;

internal static class PlayerText
{
    private static readonly Dictionary<string, string> Attributes = new()
    {
        ["Crossing"] = "Cruzamentos", ["Dribbling"] = "Drible", ["Finishing"] = "Finalização",
        ["Heading"] = "Cabeceamento", ["LongShots"] = "Remates de longe", ["Marking"] = "Marcação",
        ["OffTheBall"] = "Sem bola", ["Passing"] = "Passe", ["PenaltyTaking"] = "Penáltis",
        ["Tackling"] = "Desarme", ["Vision"] = "Visão de jogo", ["Handling"] = "Segurança de mãos",
        ["AerialReach"] = "Alcance aéreo", ["CommandOfArea"] = "Comando da área",
        ["Communication"] = "Comunicação", ["Kicking"] = "Pontapé", ["Throwing"] = "Lançamento",
        ["Anticipation"] = "Antecipação", ["Decisions"] = "Decisões", ["OneOnOnes"] = "Um para um",
        ["Positioning"] = "Posicionamento", ["Reflexes"] = "Reflexos", ["FirstTouch"] = "Primeiro toque",
        ["Technique"] = "Técnica", ["Flair"] = "Imprevisibilidade", ["Corners"] = "Cantos",
        ["Teamwork"] = "Trabalho de equipa", ["WorkRate"] = "Índice de trabalho",
        ["LongThrows"] = "Lançamentos longos", ["Eccentricity"] = "Excentricidade",
        ["RushingOut"] = "Saídas", ["Punching"] = "Socos", ["Acceleration"] = "Aceleração",
        ["FreeKicks"] = "Livres", ["Strength"] = "Força", ["Stamina"] = "Resistência",
        ["Pace"] = "Velocidade", ["JumpingReach"] = "Impulsão", ["Leadership"] = "Liderança",
        ["Dirtiness"] = "Jogo sujo", ["Balance"] = "Equilíbrio", ["Bravery"] = "Coragem",
        ["Consistency"] = "Consistência", ["Aggression"] = "Agressividade", ["Agility"] = "Agilidade",
        ["ImportantMatches"] = "Jogos importantes", ["InjuryProneness"] = "Propensão a lesões",
        ["Versatility"] = "Versatilidade", ["NaturalFitness"] = "Condição física natural",
        ["Determination"] = "Determinação", ["Composure"] = "Compostura", ["Concentration"] = "Concentração",
        ["Adaptability"] = "Adaptabilidade", ["Ambition"] = "Ambição", ["Loyalty"] = "Lealdade",
        ["Pressure"] = "Pressão", ["Professionalism"] = "Profissionalismo",
        ["Sportsmanship"] = "Desportivismo", ["Temperament"] = "Temperamento", ["Controversy"] = "Controvérsia"
    };

    private static readonly Dictionary<string, string> Positions = new()
    {
        ["GK"] = "GR", ["SW"] = "LIB", ["DL"] = "DE", ["DC"] = "DC", ["DR"] = "DD",
        ["DM"] = "MD", ["ML"] = "ME", ["MC"] = "MC", ["MR"] = "MDir", ["AML"] = "MOE",
        ["AMC"] = "MOC", ["AMR"] = "MOD", ["ST"] = "PL", ["WBL"] = "ALE", ["WBR"] = "ALD"
    };

    internal static string Value(int? value) => value?.ToString() ?? "Desconhecido";

    internal static string Describe(Player player)
    {
        string availability = player.Availability switch
        {
            Availability.Available => "Disponível",
            Availability.Unavailable => "Indisponível",
            _ => "Desconhecida"
        };

        string traits = player.Traits is not { } knownTraits ? "Desconhecidas" :
            knownTraits.IsEmpty ? "Nenhuma" : string.Join(", ", knownTraits);
        var text = new StringBuilder()
            .AppendLine(player.Name)
            .AppendLine($"Capacidade atual {Value(player.CurrentAbility)}")
            .AppendLine($"Capacidade potencial {Value(player.PotentialAbility)}")
            .AppendLine($"Pé esquerdo {Value(player.LeftFoot)} · Direito {Value(player.RightFoot)}")
            .AppendLine($"Disponibilidade {availability}")
            .AppendLine($"Características individuais {traits}");

        if (player.Positions.Count > 0)
        {
            text.AppendLine().AppendLine("Familiaridade posicional");
            foreach (var (position, rating) in player.Positions.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key))
                text.AppendLine($"{Positions.GetValueOrDefault(position, position)}  {Value(rating)}");
        }

        foreach (var group in player.Attributes.GroupBy(attribute => attribute.Group).OrderBy(group => group.Key))
        {
            string label = group.Key switch
            {
                AttributeGroup.Technical => "Atributos técnicos",
                AttributeGroup.Mental => "Atributos mentais",
                AttributeGroup.Physical => "Atributos físicos",
                AttributeGroup.Goalkeeping => "Atributos de guarda-redes",
                _ => "Atributos ocultos"
            };
            text.AppendLine().AppendLine(label);
            foreach (var attribute in group)
                text.AppendLine($"{Attributes.GetValueOrDefault(attribute.Key, attribute.Key)}  {Value(attribute.Value)}");
        }

        return text.ToString().TrimEnd();
    }
}
