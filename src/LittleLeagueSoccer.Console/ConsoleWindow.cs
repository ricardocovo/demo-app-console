using LittleLeagueSoccer.Console.Core.Api;
using LittleLeagueSoccer.Console.Core.Search;
using Terminal.Gui;

namespace LittleLeagueSoccer.ConsoleApp;

internal enum EntityKind
{
    Championships,
    Teams,
    Players,
    Games,
    PlayerStats
}

internal sealed record EntityRow(EntityKind Kind, int Id, string Display, string SearchText)
{
    public override string ToString() => Display;
}

internal sealed class ConsoleWindow : Window
{
    private readonly ILeagueReadClient _client;
    private readonly string _apiUrl;
    private readonly ListView _entitySelector;
    private readonly ListView _records;
    private readonly TextField _search;
    private readonly TextView _detail;
    private readonly Label _status;
    private readonly Dictionary<EntityKind, IReadOnlyList<EntityRow>> _allRows = new();
    private readonly Dictionary<EntityKind, ApiError> _collectionErrors = new();
    private readonly Dictionary<int, string> _championshipNames = new();
    private readonly Dictionary<int, string> _teamNames = new();
    private readonly Dictionary<int, string> _playerNames = new();
    private readonly Dictionary<int, GameDto> _gamesById = new();
    private IReadOnlyList<EntityRow> _visibleRows = Array.Empty<EntityRow>();
    private EntityKind _selectedKind;
    private int _selectionVersion;
    private CancellationTokenSource? _refreshCancellation;
    private CancellationTokenSource? _detailCancellation;

    public ConsoleWindow(ILeagueReadClient client, string apiUrl)
    {
        _client = client;
        _apiUrl = apiUrl;
        Title = "Little League — READ-ONLY";
        X = 0;
        Y = 1;
        Width = Dim.Fill();
        Height = Dim.Fill();

        _entitySelector = new ListView(Enum.GetNames<EntityKind>())
        {
            X = 0,
            Y = 0,
            Width = 19,
            Height = Dim.Fill(2),
            CanFocus = true
        };
        _entitySelector.SelectedItemChanged += args =>
        {
            _selectedKind = (EntityKind)args.Item;
            ApplySearch();
        };

        var searchLabel = new Label("Filter (terms are ANDed):")
        {
            X = Pos.Right(_entitySelector) + 1,
            Y = 0,
            Width = 25,
            Height = 1
        };
        _search = new TextField
        {
            X = Pos.Right(searchLabel),
            Y = 0,
            Width = Dim.Fill(),
            Height = 1
        };
        _search.TextChanged += _ => ApplySearch();

        _records = new ListView
        {
            X = Pos.Right(_entitySelector) + 1,
            Y = 1,
            Width = Dim.Percent(52),
            Height = Dim.Fill(2)
        };
        _records.SelectedItemChanged += _ => LoadSelectedDetail();
        _records.OpenSelectedItem += _ => LoadSelectedDetail();

        _detail = new TextView
        {
            X = Pos.Right(_records) + 1,
            Y = 1,
            Width = Dim.Fill(),
            Height = Dim.Fill(2),
            ReadOnly = true,
            WordWrap = true
        };

        var refresh = new Button("Refresh")
        {
            X = 0,
            Y = Pos.Bottom(_entitySelector),
            IsDefault = false
        };
        refresh.Clicked += () => RefreshAll();

        var quit = new Button("Quit")
        {
            X = Pos.Right(refresh) + 1,
            Y = Pos.Bottom(_entitySelector)
        };
        quit.Clicked += () => Application.RequestStop();

        _status = new Label($"READ-ONLY  |  API: {_apiUrl}  |  Select a row to inspect  |  Refresh reloads")
        {
            X = 0,
            Y = Pos.Bottom(_entitySelector) + 1,
            Width = Dim.Fill(),
            Height = 1
        };

        Add(_entitySelector, searchLabel, _search, _records, _detail, refresh, quit, _status);
        _selectedKind = EntityKind.Championships;
        RefreshAll();
    }

    private async void RefreshAll()
    {
        _refreshCancellation?.Cancel();
        _refreshCancellation?.Dispose();
        _refreshCancellation = new CancellationTokenSource();
        var cancellationToken = _refreshCancellation.Token;
        _detailCancellation?.Cancel();
        _status.Text = $"Loading collections from {_apiUrl}…";
        _detail.Text = "Loading…";
        try
        {
            var championshipsTask = _client.GetChampionshipsAsync(cancellationToken);
            var teamsTask = _client.GetTeamsAsync(cancellationToken: cancellationToken);
            var playersTask = _client.GetPlayersAsync(cancellationToken: cancellationToken);
            var gamesTask = _client.GetGamesAsync(cancellationToken: cancellationToken);
            var statsTask = _client.GetPlayerStatsAsync(cancellationToken: cancellationToken);
            await Task.WhenAll(championshipsTask, teamsTask, playersTask, gamesTask, statsTask).ConfigureAwait(false);

            Application.MainLoop.Invoke(() =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                var championshipResult = championshipsTask.Result;
                var teamResult = teamsTask.Result;
                var playerResult = playersTask.Result;
                var gameResult = gamesTask.Result;
                var statsResult = statsTask.Result;
                var championships = championshipResult.Value ?? Array.Empty<ChampionshipDto>();
                var teams = teamResult.Value ?? Array.Empty<TeamDto>();
                var players = playerResult.Value ?? Array.Empty<PlayerDto>();
                var games = gameResult.Value ?? Array.Empty<GameDto>();
                var stats = statsResult.Value ?? Array.Empty<PlayerStatsDto>();

                _collectionErrors.Clear();
                AddError(EntityKind.Championships, championshipResult);
                AddError(EntityKind.Teams, teamResult);
                AddError(EntityKind.Players, playerResult);
                AddError(EntityKind.Games, gameResult);
                AddError(EntityKind.PlayerStats, statsResult);

                _championshipNames.Clear();
                foreach (var item in championships)
                {
                    _championshipNames[item.Id] = item.Name;
                }

                _teamNames.Clear();
                foreach (var item in teams)
                {
                    _teamNames[item.Id] = item.Name;
                }

                _playerNames.Clear();
                foreach (var item in players)
                {
                    _playerNames[item.Id] = item.Name;
                }

                _gamesById.Clear();
                foreach (var item in games)
                {
                    _gamesById[item.Id] = item;
                }

                _allRows[EntityKind.Championships] = championships.Select(item =>
                    new EntityRow(EntityKind.Championships, item.Id, $"{item.Name} ({item.Year})  #{item.Id}",
                        $"{item.Name} {item.Year} {item.Id}")).ToArray();
                _allRows[EntityKind.Teams] = teams.Select(item =>
                    new EntityRow(EntityKind.Teams, item.Id, $"{item.Name}  —  {_championshipNames.GetValueOrDefault(item.ChampionshipId, $"Championship #{item.ChampionshipId}")}  #{item.Id}",
                        $"{item.Name} {_championshipNames.GetValueOrDefault(item.ChampionshipId)} {item.ChampionshipId} {item.Id}")).ToArray();
                _allRows[EntityKind.Players] = players.Select(item =>
                    new EntityRow(EntityKind.Players, item.Id, $"{item.Name}, age {item.Age}  —  {_teamNames.GetValueOrDefault(item.TeamId, $"Team #{item.TeamId}")}  #{item.Id}",
                        $"{item.Name} {item.Age} {_teamNames.GetValueOrDefault(item.TeamId)} {item.TeamId} {item.Id}")).ToArray();
                _allRows[EntityKind.Games] = games.Select(item =>
                    new EntityRow(EntityKind.Games, item.Id, $"{item.Date:yyyy-MM-dd}  {_teamNames.GetValueOrDefault(item.TeamAId, $"Team #{item.TeamAId}")} vs {_teamNames.GetValueOrDefault(item.TeamBId, $"Team #{item.TeamBId}")}  #{item.Id}",
                        $"{item.Date:yyyy-MM-dd} {_teamNames.GetValueOrDefault(item.TeamAId)} {_teamNames.GetValueOrDefault(item.TeamBId)} {item.TeamAId} {item.TeamBId} {item.Id}")).ToArray();
                _allRows[EntityKind.PlayerStats] = stats.Select(item =>
                {
                    var gameDate = _gamesById.TryGetValue(item.GameId, out var game) ? game.Date.ToString("yyyy-MM-dd") : string.Empty;
                    return new EntityRow(EntityKind.PlayerStats, item.Id,
                        $"{_playerNames.GetValueOrDefault(item.PlayerId, $"Player #{item.PlayerId}")}  {item.Position}  G:{item.Goals} A:{item.Assists}  #{item.Id}",
                        $"{_playerNames.GetValueOrDefault(item.PlayerId)} {item.Position} {gameDate} {item.MinutesPlayed} {item.Goals} {item.Assists} {item.GameId} {item.PlayerId} {item.Id}");
                }).ToArray();

                var failed = _collectionErrors.Select(pair => $"{pair.Key}: {pair.Value.Message}");
                _status.Text = $"READ-ONLY  |  API: {_apiUrl}  |  {string.Join("  |  ", failed)}";
                ApplySearch();
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private void ApplySearch()
    {
        _detailCancellation?.Cancel();
        _allRows.TryGetValue(_selectedKind, out var rows);
        rows ??= Array.Empty<EntityRow>();
        var filtered = EntitySearchFilter.Apply(rows, _search.Text?.ToString(), row => row.SearchText);
        _visibleRows = filtered;
        _records.SetSource(filtered.Select(row => row.Display).ToList());
        _records.SetNeedsDisplay();

        var count = filtered.Count == rows.Count ? $"{rows.Count}" : $"{filtered.Count}/{rows.Count}";
        _detail.Text = rows.Count == 0
            ? _collectionErrors.TryGetValue(_selectedKind, out var error)
                ? $"{ErrorText(error)}\n\nUse Refresh to retry or check the API URL."
                : "No records found. Use Refresh to reload."
            : filtered.Count == 0
                ? $"No matches for “{_search.Text}”. Clear the filter to see all records."
                : $"Select a {_selectedKind.ToString().TrimEnd('s')} to view details.\n\n{count} records shown.";

        var errorHint = _collectionErrors.TryGetValue(_selectedKind, out var collectionError)
            ? $"  |  Load error: {collectionError.Message}"
            : string.Empty;
        _status.Text = $"READ-ONLY  |  API: {_apiUrl}  |  {_selectedKind}: {count}{errorHint}  |  Refresh reloads  |  Search is local";
    }

    private async void LoadSelectedDetail()
    {
        if (_records.SelectedItem < 0 || _records.SelectedItem >= _visibleRows.Count)
        {
            return;
        }

        _detailCancellation?.Cancel();
        _detailCancellation?.Dispose();
        _detailCancellation = new CancellationTokenSource();
        var cancellationToken = _detailCancellation.Token;
        var row = _visibleRows[_records.SelectedItem];
        var version = ++_selectionVersion;
        _detail.Text = "Loading details…";
        try
        {
            var text = await GetDetailsAsync(row, cancellationToken).ConfigureAwait(false);
            Application.MainLoop.Invoke(() =>
            {
                if (version == _selectionVersion && !cancellationToken.IsCancellationRequested)
                {
                    _detail.Text = text;
                }
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task<string> GetDetailsAsync(EntityRow row, CancellationToken cancellationToken)
    {
        switch (row.Kind)
        {
            case EntityKind.Championships:
            {
                var item = await _client.GetChampionshipAsync(row.Id, cancellationToken).ConfigureAwait(false);
                var related = await _client.GetChampionshipTeamsAsync(row.Id, cancellationToken).ConfigureAwait(false);
                if (!item.IsSuccess) return ErrorText(item.Error!);
                return $"Championship #{item.Value!.Id}\nName: {item.Value.Name}\nYear: {item.Value.Year}\n\nTeams\n{FormatList(related, team => $"{team.Name} (#{team.Id})")}";
            }
            case EntityKind.Teams:
            {
                var item = await _client.GetTeamAsync(row.Id, cancellationToken).ConfigureAwait(false);
                if (!item.IsSuccess) return ErrorText(item.Error!);
                var playersTask = _client.GetTeamPlayersAsync(row.Id, cancellationToken);
                var gamesTask = _client.GetTeamGamesAsync(row.Id, cancellationToken);
                await Task.WhenAll(playersTask, gamesTask).ConfigureAwait(false);
                var team = item.Value!;
                return $"Team #{team.Id}\nName: {team.Name}\nChampionship: {_championshipNames.GetValueOrDefault(team.ChampionshipId, $"#{team.ChampionshipId}")}\n\nPlayers\n{FormatList(playersTask.Result, player => $"{player.Name}, age {player.Age} (#{player.Id})")}\n\nGames\n{FormatList(gamesTask.Result, game => $"{game.Date:yyyy-MM-dd} vs {_teamNames.GetValueOrDefault(game.TeamAId == team.Id ? game.TeamBId : game.TeamAId, "another team")} (#{game.Id})")}";
            }
            case EntityKind.Players:
            {
                var item = await _client.GetPlayerAsync(row.Id, cancellationToken).ConfigureAwait(false);
                if (!item.IsSuccess) return ErrorText(item.Error!);
                var totalsTask = _client.GetPlayerTotalsAsync(row.Id, cancellationToken: cancellationToken);
                var statsTask = _client.GetPlayerStatsAsync(playerId: row.Id, cancellationToken: cancellationToken);
                await Task.WhenAll(totalsTask, statsTask).ConfigureAwait(false);
                var player = item.Value!;
                var totals = totalsTask.Result.IsSuccess ? FormatTotals(totalsTask.Result.Value!) : ErrorText(totalsTask.Result.Error!);
                var stats = FormatList(statsTask.Result, stat =>
                    $"{_gamesById.GetValueOrDefault(stat.GameId)?.Date:yyyy-MM-dd} {stat.Position}, {stat.MinutesPlayed} min, goals {stat.Goals}, assists {stat.Assists}");
                return $"Player #{player.Id}\nName: {player.Name}\nAge: {player.Age}\nTeam: {_teamNames.GetValueOrDefault(player.TeamId, $"#{player.TeamId}")}\n\nCareer totals\n{totals}\n\nGame stats\n{stats}";
            }
            case EntityKind.Games:
            {
                var item = await _client.GetGameAsync(row.Id, cancellationToken).ConfigureAwait(false);
                if (!item.IsSuccess) return ErrorText(item.Error!);
                var stats = await _client.GetGameStatsAsync(row.Id, cancellationToken).ConfigureAwait(false);
                var game = item.Value!;
                return $"Game #{game.Id}\nDate: {game.Date:yyyy-MM-dd}\nTeam A: {_teamNames.GetValueOrDefault(game.TeamAId, $"#{game.TeamAId}")}\nTeam B: {_teamNames.GetValueOrDefault(game.TeamBId, $"#{game.TeamBId}")}\n\nPlayer stat lines\n{FormatList(stats, stat => $"{stat.PlayerName} — {stat.Position}, {stat.MinutesPlayed} min, starter={stat.Starter}, goals {stat.Goals}, assists {stat.Assists}")}";
            }
            case EntityKind.PlayerStats:
            {
                var item = await _client.GetPlayerStatAsync(row.Id, cancellationToken).ConfigureAwait(false);
                if (!item.IsSuccess) return ErrorText(item.Error!);
                var stat = item.Value!;
                var date = _gamesById.GetValueOrDefault(stat.GameId)?.Date.ToString("yyyy-MM-dd") ?? "unknown date";
                return $"Player stats #{stat.Id}\nPlayer: {_playerNames.GetValueOrDefault(stat.PlayerId, $"#{stat.PlayerId}")}\nGame: {date} (#{stat.GameId})\nPosition: {stat.Position}\nMinutes played: {stat.MinutesPlayed}\nStarter: {stat.Starter}\nGoals: {stat.Goals}\nAssists: {stat.Assists}";
            }
            default:
                return "Unsupported entity.";
        }
    }

    private static string FormatList<T>(ApiResult<IReadOnlyList<T>> result, Func<T, string> format)
    {
        if (!result.IsSuccess)
        {
            return ErrorText(result.Error!);
        }

        return result.Value!.Count == 0 ? "(none)" : string.Join(Environment.NewLine, result.Value.Select(format));
    }

    private static string FormatTotals(PlayerTotalsDto totals) =>
        $"Games: {totals.GamesPlayed}, starts: {totals.Starts}, minutes: {totals.MinutesPlayed}, goals: {totals.Goals}, assists: {totals.Assists}";

    private static string ErrorText(ApiError error) =>
        error.Kind == ApiErrorKind.NotFound
            ? "This record no longer exists. Press Refresh to reload."
            : $"API error{(error.StatusCode is int status ? $" (HTTP {status})" : string.Empty)}: {error.Message}";

    private void AddError<T>(EntityKind kind, ApiResult<IReadOnlyList<T>> result)
    {
        if (result.Error is not null)
        {
            _collectionErrors[kind] = result.Error;
        }
    }
}
