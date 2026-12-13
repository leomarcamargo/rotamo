using Rotamo.Accounts.Application.Commands.UploadPhoto;
using Rotamo.Accounts.Application.Options;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class UploadPhotoCommandValidatorTests
{
    private readonly UploadPhotoCommandValidator _uploadPhotoCommandValidator =
        new(MsOptions.Create(new PhotoOptions { MaxBytes = 1000 }));

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public void Validate_WhenTheSizeIsWithinTheLimit_ShouldPass(long length)
    {
        var command = new UploadPhotoCommand(Guid.CreateVersion7(), Stream.Null, length);

        _uploadPhotoCommandValidator.Validate(command).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void Validate_WhenTheFileIsEmptyOrTooLarge_ShouldFailOnTheLength(long length)
    {
        var command = new UploadPhotoCommand(Guid.CreateVersion7(), Stream.Null, length);

        var result = _uploadPhotoCommandValidator.Validate(command);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(UploadPhotoCommand.Length));
    }
}
