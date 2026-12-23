using Microsoft.Extensions.Logging;

namespace PwWorldGen.App.CaveGame;

public class GameLoopWatcher : IDisposable
{
    private CaveGameInstance _caveGameInstance;
    private ILogger<GameLoopWatcher> _logger;
    private Task? _watcherTask;
    private CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

    public GameLoopWatcher(ILogger<GameLoopWatcher> logger, CaveGameInstance caveGameInstance)
    {
        _logger = logger;
        _caveGameInstance = caveGameInstance;
    }

    public Task Start()
    {
        if (_watcherTask != null)
        {
            throw new InvalidOperationException("Watcher already running.");
        }
            
        var token = _cancellationTokenSource.Token;
        _watcherTask = Task.Run(async () =>
        {
            try
            {
                await Watch(token);
            }
            catch (TaskCanceledException ex)
            {
                // NOP
            } catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
            }
        });

        return _watcherTask;
    }

    public async Task Stop()
    {
        if (_watcherTask != null)
        {
            await _cancellationTokenSource.CancelAsync();
            await _watcherTask;
            _watcherTask = null;
        }
        
        _cancellationTokenSource.Dispose();
        _cancellationTokenSource = new CancellationTokenSource();
    }

    public async Task Watch(CancellationToken cancellationToken)
    {
        // Always just start a round.
        await _caveGameInstance.StartRound();
        
        while (!cancellationToken.IsCancellationRequested)
        {
            if (_caveGameInstance.State == GameState.Finished)
            {
                await Task.Delay(1000, cancellationToken);
                await _caveGameInstance.StartRound();
            }
            
            await Task.Delay(200, cancellationToken);
        }
    }

    public void Dispose()
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
    }
}