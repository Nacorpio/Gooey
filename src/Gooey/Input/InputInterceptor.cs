namespace Gooey.Input;

/// <summary>Logic that sees an Input Event before the Behaviors of the Element it is attached to, and can handle it.</summary>
/// <typeparam name="TInput">The case of Input Event that the Interceptor is asked about.</typeparam>
/// <param name="input">The Input Event.</param>
/// <param name="context">Where the event is on its route, and the way to handle it.</param>
public delegate void InputInterceptor<TInput>(in TInput input, ref InputContext context)
    where TInput : struct, IInputCase<TInput>;
