namespace Spectre.Console;

internal sealed class ProgressRefreshThread : IDisposable
{
    private readonly ProgressContext _context;
    private readonly TimeSpan _refreshRate;
    private readonly ManualResetEvent _stopped;
    private readonly Thread? _thread;

    public ProgressRefreshThread(ProgressContext context, TimeSpan refreshRate)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _refreshRate = refreshRate;
        _stopped = new ManualResetEvent(false);

        _thread = new Thread(Run);
        _thread.IsBackground = true;
        _thread.Start();
    }

    internal bool IsAlive => _thread?.IsAlive == true;

    public void Dispose()
    {
        if (_thread == null)
        {
            return;
        }

        _stopped.Set();
        _thread.Join();

        _stopped.Dispose();
    }

    private void Run()
    {
        try
        {
            while (!_stopped.WaitOne(_refreshRate))
            {
                _context.Refresh();
            }
        }
        finally
        {
            _stopped.Reset();
        }
    }
}