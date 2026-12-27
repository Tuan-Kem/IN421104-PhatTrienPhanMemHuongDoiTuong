namespace EduHub.Tests.Clubs;

public class CreateClubCommandTests
{
    // TODO: CreateClub_WithValidName_SavesAndReturnsClub
    //       - mock IClubRepository, gọi CreateClubCommandHandler
    //       - Assert tên CLB, và Verify AddAsync được gọi đúng 1 lần
    [Fact]
    public async Task CreateClub_WithValidName_SavesAndReturnsClub()
    {
        var handler = new CreateClubCommandHandler(_repo.Object);

        var club = await handler.HandleAsync(new CreateClubCommand("  CLB Lập trình  ", "mô tả"));

        club.Name.Should().Be("CLB Lập trình");
        _repo.Verify(r => r.AddAsync(club, default), Times.Once);
    }
    // TODO: CreateClub_WhenNameEmpty_ThrowsValidationException
    //       - dùng [Theory] với "" và "   "
    //       - Verify AddAsync KHÔNG được gọi (Times.Never)
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateClub_WhenNameEmpty_ThrowsValidationException(string name)
    {
        var handler = new CreateClubCommandHandler(_repo.Object);

        var act = () => handler.HandleAsync(new CreateClubCommand(name, null));

        await act.Should().ThrowAsync<ValidationException>();
        _repo.Verify(r => r.AddAsync(It.IsAny<Club>(), default), Times.Never);
    }
}
