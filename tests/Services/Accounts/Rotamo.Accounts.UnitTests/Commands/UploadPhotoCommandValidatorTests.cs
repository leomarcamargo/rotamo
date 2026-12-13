using Rotamo.Accounts.Application.Commands.UploadPhoto;
using Rotamo.Accounts.Application.Constants;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class UploadPhotoCommandValidatorTests
{
    private readonly UploadPhotoCommandValidator _uploadPhotoCommandValidator = new();

    [Theory]
    [InlineData(1)]
    [InlineData(UploadLimits.ProfilePhotoBytes)]
    public void Validate_WhenTheSizeIsWithinTheLimit_ShouldPass(long length)
    {
        var command = new UploadPhotoCommand(Guid.CreateVersion7(), Stream.Null, length, "photo.jpg");

        _uploadPhotoCommandValidator.Validate(command).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(UploadLimits.ProfilePhotoBytes + 1)]
    public void Validate_WhenTheFileIsEmptyOrTooLarge_ShouldFailOnTheLength(long length)
    {
        var command = new UploadPhotoCommand(Guid.CreateVersion7(), Stream.Null, length, "photo.jpg");

        var result = _uploadPhotoCommandValidator.Validate(command);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(UploadPhotoCommand.Length));
    }
}
