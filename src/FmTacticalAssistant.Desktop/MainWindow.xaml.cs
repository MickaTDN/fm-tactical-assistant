using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using FmTacticalAssistant.Core;
using FmTacticalAssistant.Reader;

namespace FmTacticalAssistant.Desktop;

public partial class MainWindow : Window
{
    private readonly ISquadSource live = new LiveSquadSource();
    private readonly ISquadSource synthetic = new SyntheticSquadSource();
    private readonly CancellationTokenSource lifetime = new();
    private readonly DispatcherTimer monitor = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool busy;

    public MainWindow()
    {
        InitializeComponent();
        monitor.Tick += MonitorConnection;
        if (Environment.GetCommandLineArgs().Contains("--synthetic", StringComparer.Ordinal))
            Loaded += LoadSynthetic;
    }

    private async void Synchronize(object sender, RoutedEventArgs e) => await Load(live);
    private async void LoadSynthetic(object sender, RoutedEventArgs e) => await Load(synthetic);

    private async Task Load(ISquadSource source)
    {
        if (busy)
            return;

        busy = true;
        monitor.Stop();
        SyncButton.IsEnabled = SyntheticButton.IsEnabled = false;
        ClearRoster();
        StatusText.Text = "A preparar o instantâneo do plantel…";
        CancellationToken token = lifetime.Token;
        try
        {
            CaptureResult result = await Task.Run(() => source.Capture(token), token);
            token.ThrowIfCancellationRequested();
            StatusText.Text = Describe(result.State);
            if (result.Snapshot is { } snapshot)
            {
                ClubText.Text = snapshot.Club;
                Roster.ItemsSource = snapshot.Players.Select(player => new PlayerRow(player)).ToArray();
                Roster.SelectedIndex = 0;
                if (!snapshot.IsSynthetic)
                    monitor.Start();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        finally
        {
            if (!token.IsCancellationRequested)
                SyncButton.IsEnabled = SyntheticButton.IsEnabled = true;
            busy = false;
        }
    }

    private async void MonitorConnection(object? sender, EventArgs e)
    {
        if (busy)
            return;
        busy = true;
        CancellationToken token = lifetime.Token;
        try
        {
            ConnectionState state = await Task.Run(() => live.CheckCurrent(token), token);
            token.ThrowIfCancellationRequested();
            if (state == ConnectionState.Ready)
                return;
            monitor.Stop();
            ClearRoster();
            StatusText.Text = Describe(state);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        finally
        {
            busy = false;
        }
    }

    private void ClearRoster()
    {
        Roster.ItemsSource = null;
        ClubText.Text = "Sem clube selecionado";
        PlayerDetails.Text = "Selecione um jogador para ver os detalhes.";
    }

    private void SelectPlayer(object sender, SelectionChangedEventArgs e)
    {
        PlayerDetails.Text = Roster.SelectedItem is PlayerRow row
            ? PlayerText.Describe(row.Player)
            : "Selecione um jogador para ver os detalhes.";
    }

    protected override void OnClosed(EventArgs e)
    {
        monitor.Stop();
        lifetime.Cancel();
        lifetime.Dispose();
        base.OnClosed(e);
    }

    private static string Describe(ConnectionState state) => state switch
    {
        ConnectionState.Ready => "Plantel lido. Valores desconhecidos são indicados nos detalhes.",
        ConnectionState.Synthetic => "Modo de demonstração · dados sintéticos.",
        ConnectionState.TermsPending => "Sincronização bloqueada. A verificação dos termos da Steam e da editora está pendente.",
        ConnectionState.GameClosed => "O FM27 está fechado.",
        ConnectionState.AccessDenied => "O Windows recusou o acesso ao FM27.",
        ConnectionState.UnsupportedBuild => "Versão não reconhecida. É necessário o FM27 Steam 27.1.1 + 2511875.",
        ConnectionState.Loading => "O FM27 ainda está a carregar.",
        ConnectionState.ClubNotFound => "Não foi possível identificar o clube treinado. Confirme se existe uma carreira aberta.",
        ConnectionState.AmbiguousClub => "Foram encontradas várias sessões ou equipas treinadas.",
        ConnectionState.IncompleteRead => "Leitura incompleta. Sincronize de novo quando a carreira estiver carregada.",
        ConnectionState.SessionChanged => "A sessão ou o plantel mudou. Sincronize novamente.",
        ConnectionState.Expired => "O instantâneo expirou. Sincronize novamente.",
        _ => "A leitura requer Windows x64."
    };
}

internal sealed record PlayerRow(Player Player)
{
    public uint Uid => Player.Uid;
    public string Name => Player.Name;
    public string Age => PlayerText.Value(Player.Age);
    public string Team => Player.Team switch
    {
        SquadTeam.FirstTeam => "Principal",
        SquadTeam.Reserves => "Reservas",
        SquadTeam.Youth => "Jovens",
        _ => "Desconhecida"
    };
    public string Loan => Player.Loan switch
    {
        LoanStatus.None => "Sem empréstimo",
        LoanStatus.In => "Recebido",
        LoanStatus.Out => "Cedido",
        _ => "Desconhecido"
    };
}
