namespace Test.Suporte.Api;

public sealed class PortaoDeTeste
{
    private readonly TaskCompletionSource _entrada = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _liberacao = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task EsperarAsync(CancellationToken cancellationToken)
    {
        _entrada.TrySetResult();
        await _liberacao.Task.WaitAsync(cancellationToken);
    }

    public Task AguardarEntradaAsync(CancellationToken cancellationToken = default) => _entrada.Task.WaitAsync(cancellationToken);

    public void Liberar() => _liberacao.TrySetResult();
}
