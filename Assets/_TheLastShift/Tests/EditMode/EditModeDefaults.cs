using NUnit.Framework;
using TheLastShift.Progression;

// Không namespace: áp dụng cho mọi test EditMode. Test cũ dựng scene theo luồng bàn PC trong Editor.
[SetUpFixture]
public sealed class EditModeRecoveryDefaults
{
    [OneTimeSetUp] public void Bench() => GameProgressionManager.ModeOverride = RecoveryMode.WindowsBench;
    [OneTimeTearDown] public void Restore() => GameProgressionManager.ModeOverride = null;
}
