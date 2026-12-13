using Microsoft.Extensions.Logging.Abstractions;
using Rotamo.Accounts.Application.Commands.EnsureAccount;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class EnsureAccountCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly EnsureAccountCommandHandler _ensureAccountCommandHandler;

    public EnsureAccountCommandHandlerTests()
    {
        var photoService = new PhotoService(
            new FakeStorageProvider(),
            MsOptions.Create(new PhotoOptions()),
            NullLogger<PhotoService>.Instance);

        _ensureAccountCommandHandler = new EnsureAccountCommandHandler(_fakeAccountRepository, photoService);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_WhenTheAccountIsNew_ShouldCreateItFromTheToken()
    {
        var id = Guid.CreateVersion7();

        var account = await _ensureAccountCommandHandler.Handle(
            new EnsureAccountCommand(id, "Ana Souza", "ana@demo.rotamo.local"),
            Cancellation);

        account.Id.ShouldBe(id);
        account.Name.ShouldBe("Ana Souza");
        _fakeAccountRepository.Stored.ShouldHaveSingleItem().Id.ShouldBe(id);
    }

    [Fact]
    public async Task Handle_WhenTheAccountExists_ShouldReturnItWithoutChangingTheName()
    {
        var existing = Account.Register(Guid.CreateVersion7(), "Ana Maria", "ana@demo.rotamo.local");
        _fakeAccountRepository.Stored.Add(existing);

        var account = await _ensureAccountCommandHandler.Handle(
            new EnsureAccountCommand(existing.Id, "Ana from the token", "ana@demo.rotamo.local"),
            Cancellation);

        account.Name.ShouldBe("Ana Maria");
        _fakeAccountRepository.Stored.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WhenTheTokenCarriesANewEmail_ShouldUpdateTheAccount()
    {
        var existing = Account.Register(Guid.CreateVersion7(), "Ana Maria", "ana@demo.rotamo.local");
        _fakeAccountRepository.Stored.Add(existing);

        var account = await _ensureAccountCommandHandler.Handle(
            new EnsureAccountCommand(existing.Id, "Ana", "ana.nova@demo.rotamo.local"),
            Cancellation);

        account.Email.ShouldBe("ana.nova@demo.rotamo.local");
        existing.Email.ShouldBe("ana.nova@demo.rotamo.local");
        account.Name.ShouldBe("Ana Maria");
    }

    [Fact]
    public async Task Handle_WhenTheEmailOnlyDiffersInCase_ShouldNotSaveAnything()
    {
        var existing = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");
        _fakeAccountRepository.Stored.Add(existing);
        _fakeAccountRepository.SaveFailure = new InvalidOperationException("Nothing should be saved.");

        await Should.NotThrowAsync(async () => await _ensureAccountCommandHandler.Handle(
            new EnsureAccountCommand(existing.Id, "Ana", "ANA@demo.rotamo.local"),
            Cancellation));
    }

    [Fact]
    public async Task Handle_WhenTheEmailBelongsToAnotherAccount_ShouldRefuse()
    {
        _fakeAccountRepository.AddFailure = new BusinessException("An account with this identifier or e-mail already exists");

        await Should.ThrowAsync<BusinessException>(
            async () => await _ensureAccountCommandHandler.Handle(
                new EnsureAccountCommand(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local"),
                Cancellation));
    }
}
