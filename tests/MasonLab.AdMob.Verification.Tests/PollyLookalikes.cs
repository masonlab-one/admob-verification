// Stand-ins with the names of Polly's refusals, so the tests need no Polly reference.
#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace Polly;

internal class ExecutionRejectedException(string message) : Exception(message);

internal sealed class TimeoutRejectedException() : ExecutionRejectedException("The attempt timed out.");
