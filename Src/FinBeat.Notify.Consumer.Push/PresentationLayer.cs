using System.Reflection;

namespace FinBeat.Notify.Consumer.Push;

public static class PresentationLayer
{
   
    public static Assembly Assembly
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)] get => typeof(PresentationLayer).Assembly;
    }

    public static string Name
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Assembly.GetName().Name!;
    }
}
