namespace RestLock.Models;

public enum LockScreenMessageType
{
    Normal,
    RestartDetected,
    ShutdownAndReturn
}

public static class LockScreenMessages
{
    public const string NormalMessage = "Go rest.\nContinue what you're doing tomorrow.";
    public const string RestartDetectedMessage = "Trying to bypass it?\nGo get some rest.\nShut down the PC.";
    public const string ShutdownAndReturnMessage = "You still have time to rest.\nPlease go rest.";
    public const string UnlockMessage = "The time is yours.\nHave a productive day.";

    public static string GetMessage(LockScreenMessageType type) => type switch
    {
        LockScreenMessageType.RestartDetected => RestartDetectedMessage,
        LockScreenMessageType.ShutdownAndReturn => ShutdownAndReturnMessage,
        _ => NormalMessage
    };
}
