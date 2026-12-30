using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Entities;
using TeamTask.Api.Enums;
using TeamTask.Api.Interfaces;
using TeamTask.Api.Services;

namespace TeamTask.Tests;

[TestClass]
public class WorkItemServiceTests
{
    private Mock<IWorkItemRepository> _repositoryMock = null!;
    private Mock<ICurrentUserService> _currentUserMock = null!;
    private WorkItemService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _repositoryMock = new Mock<IWorkItemRepository>();
        _currentUserMock = new Mock<ICurrentUserService>();

        _currentUserMock.Setup(x => x.UserId).Returns(2);
        _currentUserMock.Setup(x => x.Role).Returns(Role.Member);

        _repositoryMock
            .Setup(x => x.ExecuteSerializableAsync(
                It.IsAny<Func<Task<WorkItemResponseDto>>>()))
            .Returns((Func<Task<WorkItemResponseDto>> operation) => operation());

        _repositoryMock
            .Setup(x => x.UpdateAsync())
            .Returns(Task.CompletedTask);

        _repositoryMock
            .Setup(x => x.AddStatusHistoryAsync(It.IsAny<StatusHistory>()))
            .Returns(Task.CompletedTask);

        _service = new WorkItemService(
            _repositoryMock.Object,
            _currentUserMock.Object);
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldReject_ToDoToDone()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.ToDo);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.Done
        };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => _service.UpdateStatusAsync(1, dto));

        Assert.AreEqual(WorkItemStatus.ToDo, workItem.Status);

        VerifyNoWrites();
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldReject_BackwardTransition()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.InProgress);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.ToDo
        };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => _service.UpdateStatusAsync(1, dto));

        Assert.AreEqual(WorkItemStatus.InProgress, workItem.Status);

        VerifyNoWrites();
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldReject_IncompleteSubTasks()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.InProgress);

        _repositoryMock
            .Setup(x => x.HasIncompleteSubTasksAsync(1))
            .ReturnsAsync(true);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.Done
        };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => _service.UpdateStatusAsync(1, dto));

        Assert.AreEqual(WorkItemStatus.InProgress, workItem.Status);

        VerifyNoWrites();
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldReject_UnauthorizedUser()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.ToDo);

        _currentUserMock
            .Setup(x => x.UserId)
            .Returns(3);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.InProgress
        };

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.UpdateStatusAsync(1, dto));

        Assert.AreEqual(WorkItemStatus.ToDo, workItem.Status);

        VerifyNoWrites();
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldReject_WipLimitExceeded()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.ToDo);

        _repositoryMock
            .Setup(x => x.CountInProgressByUserIdAsync(2))
            .ReturnsAsync(3);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.InProgress
        };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => _service.UpdateStatusAsync(1, dto));

        Assert.AreEqual(WorkItemStatus.ToDo, workItem.Status);

        _repositoryMock.Verify(
            x => x.CountInProgressByUserIdAsync(2),
            Times.Once);

        VerifyNoWrites();
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldReject_ReassignmentWhenWipLimitExceeded()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.InProgress);

        _repositoryMock
            .Setup(x => x.UserExistsAsync(3))
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.CountInProgressByUserIdAsync(3))
            .ReturnsAsync(3);

        var dto = new UpdateWorkItemDto
        {
            Title = "Updated Task",
            AssignedUserId = 3,
            Priority = Priority.Medium,
            DueDate = DateTime.UtcNow.AddDays(5)
        };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => _service.UpdateAsync(1, dto));

        Assert.AreEqual(2, workItem.AssignedUserId);

        _repositoryMock.Verify(
            x => x.CountInProgressByUserIdAsync(3),
            Times.Once);

        VerifyNoWrites();
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldAllow_ThirdInProgressTask()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.ToDo);

        _repositoryMock
            .Setup(x => x.CountInProgressByUserIdAsync(2))
            .ReturnsAsync(2);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.InProgress
        };

        var result = await _service.UpdateStatusAsync(1, dto);

        Assert.AreEqual(WorkItemStatus.InProgress, workItem.Status);
        Assert.AreEqual(WorkItemStatus.InProgress, result.Status);

        VerifyStatusHistory(
            WorkItemStatus.ToDo,
            WorkItemStatus.InProgress,
            2);
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldAllow_CompletionWhenSubTasksCompleted()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.InProgress);

        _repositoryMock
            .Setup(x => x.HasIncompleteSubTasksAsync(1))
            .ReturnsAsync(false);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.Done
        };

        var result = await _service.UpdateStatusAsync(1, dto);

        Assert.AreEqual(WorkItemStatus.Done, workItem.Status);
        Assert.AreEqual(WorkItemStatus.Done, result.Status);

        VerifyStatusHistory(
            WorkItemStatus.InProgress,
            WorkItemStatus.Done,
            2);
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldAllow_AdminToChangeStatus()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.ToDo);

        _currentUserMock.Setup(x => x.UserId).Returns(1);
        _currentUserMock.Setup(x => x.Role).Returns(Role.Admin);

        _repositoryMock
            .Setup(x => x.CountInProgressByUserIdAsync(2))
            .ReturnsAsync(1);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.InProgress
        };

        var result = await _service.UpdateStatusAsync(1, dto);

        Assert.AreEqual(WorkItemStatus.InProgress, workItem.Status);
        Assert.AreEqual(WorkItemStatus.InProgress, result.Status);

        VerifyStatusHistory(
            WorkItemStatus.ToDo,
            WorkItemStatus.InProgress,
            1);
    }

    [TestMethod]
    public async Task UpdateStatusAsync_ShouldReject_AdminWhenWipLimitExceeded()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.ToDo);

        _currentUserMock.Setup(x => x.UserId).Returns(1);
        _currentUserMock.Setup(x => x.Role).Returns(Role.Admin);

        _repositoryMock
            .Setup(x => x.CountInProgressByUserIdAsync(2))
            .ReturnsAsync(3);

        var dto = new UpdateWorkItemStatusDto
        {
            Status = WorkItemStatus.InProgress
        };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => _service.UpdateStatusAsync(1, dto));

        Assert.AreEqual(WorkItemStatus.ToDo, workItem.Status);

        _repositoryMock.Verify(
            x => x.CountInProgressByUserIdAsync(2),
            Times.Once);

        VerifyNoWrites();
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldAllow_ActiveReassignmentWithinTransaction()
    {
        var workItem = ArrangeWorkItem(WorkItemStatus.InProgress);
        bool insideOperation = false;

        _repositoryMock
            .Setup(x => x.ExecuteSerializableAsync(
                It.IsAny<Func<Task<WorkItemResponseDto>>>()))
            .Returns(async (Func<Task<WorkItemResponseDto>> operation) =>
            {
                insideOperation = true;
                try
                {
                    return await operation();
                }
                finally
                {
                    insideOperation = false;
                }
            });

        _repositoryMock.Setup(x => x.GetByIdAsync(1))
            .Callback(() => Assert.IsTrue(insideOperation))
            .ReturnsAsync(workItem);
        _repositoryMock.Setup(x => x.UserExistsAsync(3))
            .ReturnsAsync(true);
        _repositoryMock.Setup(x => x.CountInProgressByUserIdAsync(3))
            .Callback(() => Assert.IsTrue(insideOperation))
            .ReturnsAsync(2);
        _repositoryMock.Setup(x => x.UpdateAsync())
            .Callback(() => Assert.IsTrue(insideOperation))
            .Returns(Task.CompletedTask);

        var result = await _service.UpdateAsync(1, new UpdateWorkItemDto
        {
            Title = "Reassigned Task",
            AssignedUserId = 3,
            Priority = Priority.Medium,
            DueDate = DateTime.UtcNow.AddDays(5)
        });

        Assert.AreEqual(3, result.AssignedUserId);
        Assert.AreEqual(WorkItemStatus.InProgress, result.Status);
        VerifySerializableOperation();
        _repositoryMock.Verify(x => x.UpdateAsync(), Times.Once);
    }

    private void VerifySerializableOperation()
    {
        _repositoryMock.Verify(x => x.ExecuteSerializableAsync(
            It.IsAny<Func<Task<WorkItemResponseDto>>>()), Times.Once);
    }

    private WorkItem ArrangeWorkItem(WorkItemStatus status)
    {
        var workItem = new WorkItem
        {
            Id = 1,
            Title = "Test Task",
            AssignedUserId = 2,
            AssignedUser = new User
            {
                Id = 2,
                Name = "Mehmet",
                Role = Role.Member
            },
            Priority = Priority.Medium,
            DueDate = DateTime.UtcNow.AddDays(5),
            Status = status
        };

        _repositoryMock
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(workItem);

        return workItem;
    }

    private void VerifyNoWrites()
    {
        VerifySerializableOperation();

        _repositoryMock.Verify(
            x => x.UpdateAsync(),
            Times.Never);

        _repositoryMock.Verify(
            x => x.AddStatusHistoryAsync(It.IsAny<StatusHistory>()),
            Times.Never);
    }

    private void VerifyStatusHistory(
        WorkItemStatus oldStatus,
        WorkItemStatus newStatus,
        int changedByUserId)
    {
        VerifySerializableOperation();

        _repositoryMock.Verify(
            x => x.AddStatusHistoryAsync(
                It.Is<StatusHistory>(h =>
                    h.WorkItemId == 1 &&
                    h.OldStatus == oldStatus &&
                    h.NewStatus == newStatus &&
                    h.ChangedByUserId == changedByUserId &&
                    h.ChangedAt != default)),
            Times.Once);

        _repositoryMock.Verify(
            x => x.UpdateAsync(),
            Times.Once);
    }
}