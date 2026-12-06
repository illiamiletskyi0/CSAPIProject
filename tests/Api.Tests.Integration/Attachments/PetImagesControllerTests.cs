using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Dtos;
using Domain.Attachments;
using Domain.Owners;
using Domain.Pets;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Tests.Common;
using Tests.Data.Owners;
using Tests.Data.Pets;
using Xunit;

namespace Api.Tests.Integration.Attachments;

public class PetImagesControllerTests : BaseIntegrationTest, IAsyncLifetime
{
    private readonly Owner _owner;
    private readonly Pet _pet;
    private readonly string _uploadRoute;

    public PetImagesControllerTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _owner = OwnersTestData.FirstTestOwner();
        _pet = PetsTestData.FirstTestPet();
        _uploadRoute = $"pets/{_pet.Id.Value}/images";
    }

    public async Task InitializeAsync()
    {
        await Context.Owners.AddAsync(_owner);
        await Context.Pets.AddAsync(_pet);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        Context.ChangeTracker.Clear();

        Context.Attachments.RemoveRange(Context.Attachments);

        await Context.SaveChangesAsync();

        Context.Pets.RemoveRange(Context.Pets);

        await Context.SaveChangesAsync();

        Context.Owners.RemoveRange(Context.Owners);

        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ShouldUploadImage()
    {
        // Arrange
        var bytes = new byte[] { 1, 2, 3, 4 };
        using var content = CreateImageContent(bytes, "pet.png", "image/png");

        // Act
        var response = await Client.PostAsync(_uploadRoute, content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var responseDto = await response.Content.ReadFromJsonAsync<AttachmentDto>(JsonOptions);
        responseDto.Should().NotBeNull();
        responseDto!.PetId.Should().Be(_pet.Id.Value);
        responseDto.OriginalName.Should().Be("pet.png");
        responseDto.ContentType.Should().Be("image/png");
        responseDto.SizeBytes.Should().Be(bytes.Length);

        var dbAttachment = await Context.Attachments
            .SingleAsync(x => x.Id == new AttachmentId(responseDto.Id));
        dbAttachment.PetId.Should().Be(_pet.Id);
        dbAttachment.StoragePath.Should().Be($"{_pet.Id.Value}/{responseDto.Id}.png");

        Factory.FileStorage.Files.Should().ContainKey(dbAttachment.StoragePath);
        Factory.FileStorage.Files[dbAttachment.StoragePath].Should().Equal(bytes);
    }

    [Fact]
    public async Task ShouldGetPetDetailsWithAttachments()
    {
        // Arrange
        using var content = CreateImageContent([1, 2, 3], "pet.png", "image/png");
        var uploadResponse = await Client.PostAsync(_uploadRoute, content);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<AttachmentDto>(JsonOptions);

        // Act
        var response = await Client.GetAsync($"pets/{_pet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pet = await response.Content.ReadFromJsonAsync<PetDetailsDto>(JsonOptions);
        pet.Should().NotBeNull();
        pet!.Id.Should().Be(_pet.Id.Value);
        pet.Attachments.Should().ContainSingle(x => x.Id == uploaded!.Id);
    }

    [Fact]
    public async Task ShouldGetPetDetailsWithoutAttachments()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"pets/{_pet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pet = await response.Content.ReadFromJsonAsync<PetDetailsDto>(JsonOptions);
        pet.Should().NotBeNull();
        pet!.Attachments.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldGetPetImages()
    {
        // Arrange
        using var content = CreateImageContent([1, 2, 3], "pet.png", "image/png");
        var uploadResponse = await Client.PostAsync(_uploadRoute, content);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<AttachmentDto>(JsonOptions);

        // Act
        var response = await Client.GetAsync(_uploadRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var images = await response.Content
            .ReadFromJsonAsync<List<AttachmentDto>>(JsonOptions);
        images.Should().NotBeNull();
        images!.Should().ContainSingle(x => x.Id == uploaded!.Id);
    }

    [Fact]
    public async Task ShouldGetEmptyPetImages()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync(_uploadRoute);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var images = await response.Content
            .ReadFromJsonAsync<List<AttachmentDto>>(JsonOptions);
        images.Should().NotBeNull();
        images!.Should().BeEmpty();
    }

    [Fact]
    public async Task ShouldNotGetPetImagesBecausePetNotFound()
    {
        // Arrange
        // Act
        var response = await Client.GetAsync($"pets/{Guid.NewGuid()}/images");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUploadImageBecausePetNotFound()
    {
        // Arrange
        using var content = CreateImageContent([1, 2, 3], "pet.png", "image/png");
        var route = $"pets/{Guid.NewGuid()}/images";

        // Act
        var response = await Client.PostAsync(route, content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ShouldNotUploadEmptyImage()
    {
        // Arrange
        using var content = CreateImageContent([], "pet.png", "image/png");

        // Act
        var response = await Client.PostAsync(_uploadRoute, content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNotUploadTooLargeImage()
    {
        // Arrange
        var bytes = new byte[10 * 1024 * 1024 + 1];
        using var content = CreateImageContent(bytes, "pet.png", "image/png");

        // Act
        var response = await Client.PostAsync(_uploadRoute, content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldNotUploadNonImage()
    {
        // Arrange
        using var content = CreateImageContent([1, 2, 3], "document.txt", "text/plain");

        // Act
        var response = await Client.PostAsync(_uploadRoute, content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShouldDownloadImage()
    {
        // Arrange
        var bytes = new byte[] { 10, 20, 30 };
        using var content = CreateImageContent(bytes, "pet.png", "image/png");
        var uploadResponse = await Client.PostAsync(_uploadRoute, content);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<AttachmentDto>(JsonOptions);

        // Act
        var response = await Client.GetAsync($"images/{uploaded!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(bytes);
    }

    [Fact]
    public async Task ShouldDeleteImage()
    {
        // Arrange
        using var content = CreateImageContent([1, 2, 3], "pet.png", "image/png");
        var uploadResponse = await Client.PostAsync(_uploadRoute, content);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<AttachmentDto>(JsonOptions);
        uploaded.Should().NotBeNull();
        var attachmentId = uploaded!.Id;
        var dbAttachment = await Context.Attachments
            .SingleAsync(x => x.Id == new AttachmentId(attachmentId));

        // Act
        var response = await Client.DeleteAsync($"images/{attachmentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Context.Attachments.AsNoTracking()
                .AnyAsync(x => x.Id == new AttachmentId(attachmentId)))
            .Should().BeFalse();
        Factory.FileStorage.Files.Should().NotContainKey(dbAttachment.StoragePath);
    }

    [Fact]
    public async Task ShouldDeletePetWithItsImage()
    {
        // Arrange
        using var content = CreateImageContent([1, 2, 3], "pet.png", "image/png");
        var uploadResponse = await Client.PostAsync(_uploadRoute, content);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<AttachmentDto>(JsonOptions);
        uploaded.Should().NotBeNull();
        var dbAttachment = await Context.Attachments
            .SingleAsync(x => x.Id == new AttachmentId(uploaded!.Id));

        // Act
        var response = await Client.DeleteAsync($"pets/{_pet.Id.Value}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Context.Attachments.AsNoTracking()
                .AnyAsync(x => x.Id == new AttachmentId(uploaded.Id)))
            .Should().BeFalse();
        Factory.FileStorage.Files.Should().NotContainKey(dbAttachment.StoragePath);
    }

    [Fact]
    public async Task ShouldNotDeleteImageBecauseNotFound()
    {
        // Arrange
        // Act
        var response = await Client.DeleteAsync($"images/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static MultipartFormDataContent CreateImageContent(
        byte[] bytes,
        string fileName,
        string contentType)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "file", fileName);
        return content;
    }
}
