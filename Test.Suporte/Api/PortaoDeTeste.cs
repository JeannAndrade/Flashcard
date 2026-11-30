namespace Test.Suporte.Api;

public sealed class PortaoDeTeste
{
    private readonly TaskCompletionSource _liberacao = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task EsperarAsync(CancellationToken cancellationToken) => _liberacao.Task.WaitAsync(cancellationToken);

    public void Liberar() => _liberacao.TrySetResult();
}
