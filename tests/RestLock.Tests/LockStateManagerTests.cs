using Moq;
using RestLock.Core.Interfaces;
using RestLock.Core.State;
using RestLock.Models;
using Xunit;

namespace RestLock.Tests;

public class LockStateManagerTests
{
    private readonly Mock<ILockStateRepository> _mockRepo;
    private readonly Mock<ITimeProvider> _mockTime;
    private readonly Mock<ISessionRepository> _mockSessionRepo;
    private readonly LockStateManager _manager;

    public LockStateManagerTests()
    {
        _mockRepo = new Mock<ILockStateRepository>();
        _mockTime = new Mock<ITimeProvider>();
        _mockSessionRepo = new Mock<ISessionRepository>();
        _manager = new LockStateManager(_mockRepo.Object, _mockTime.Object, _mockSessionRepo.Object);
    }

    [Fact]
    public void ShouldLockOnStartup_ReturnsFalse_WhenNotLocked()
    {
        _mockRepo.Setup(r => r.LoadState()).Returns(new LockState { IsLocked = false });

        var result = _manager.ShouldLockOnStartup();

        Assert.False(result);
    }

    [Fact]
    public void ShouldLockOnStartup_ReturnsFalseAndDeactivates_WhenUnlockTimePassed()
    {
        var unlockTime = new DateTime(2026, 7, 15, 7, 0, 0);
        _mockRepo.Setup(r => r.LoadState()).Returns(new LockState 
        { 
            IsLocked = true, 
            UnlockTime = unlockTime 
        });
        _mockTime.Setup(t => t.Now).Returns(unlockTime.AddMinutes(5));

        var result = _manager.ShouldLockOnStartup();

        Assert.False(result);
        _mockRepo.Verify(r => r.DeleteState(), Times.Once);
    }

    [Fact]
    public void DetermineStartupScenario_ReturnsRestartDetected_WhenLockedAndNoShutdown()
    {
        var unlockTime = new DateTime(2026, 7, 15, 7, 0, 0);
        _mockRepo.Setup(r => r.LoadState()).Returns(new LockState 
        { 
            IsLocked = true, 
            UnlockTime = unlockTime,
            LastShutdown = null
        });
        _mockTime.Setup(t => t.Now).Returns(unlockTime.AddHours(-1));

        var result = _manager.DetermineStartupScenario();

        Assert.Equal(LockScreenMessageType.RestartDetected, result);
        _mockRepo.Verify(r => r.SaveState(It.Is<LockState>(s => s.RestartDetected == true)), Times.Once);
    }

    [Fact]
    public void DetermineStartupScenario_ReturnsShutdownAndReturn_WhenLastShutdownExists()
    {
        var unlockTime = new DateTime(2026, 7, 15, 7, 0, 0);
        _mockRepo.Setup(r => r.LoadState()).Returns(new LockState 
        { 
            IsLocked = true, 
            UnlockTime = unlockTime,
            LastShutdown = new DateTime(2026, 7, 14, 22, 5, 0)
        });

        var result = _manager.DetermineStartupScenario();

        Assert.Equal(LockScreenMessageType.ShutdownAndReturn, result);
    }
}
