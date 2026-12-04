using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Application.Common.Interfaces.Storage;
using Application.Common.Settings;
using LanguageExt;
using Microsoft.Extensions.Options;

namespace Infrastructure.Storage;

public class BackblazeFileStorage(IOptions<BackblazeOptions> options) : IFileStorage
{
    public async Task SaveAsync(
        string path,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        using var client = CreateClient();

        await client.PutObjectAsync(
            new PutObjectRequest
            {
                BucketName = GetBucketName(),
                Key = path,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false,
                UseChunkEncoding = false
            },
            cancellationToken);
    }

    public async Task<Option<Stream>> OpenReadAsync(
        string path,
        CancellationToken cancellationToken)
    {
        using var client = CreateClient();

        try
        {
            using var response = await client.GetObjectAsync(
                new GetObjectRequest
                {
                    BucketName = GetBucketName(),
                    Key = path
                },
                cancellationToken);

            var content = new MemoryStream();
            await response.ResponseStream.CopyToAsync(content, cancellationToken);
            content.Position = 0;

            return Option<Stream>.Some(content);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return Option<Stream>.None;
        }
    }

    public async Task<bool> DeleteAsync(
        string path,
        CancellationToken cancellationToken)
    {
        using var client = CreateClient();

        await client.DeleteObjectAsync(
            new DeleteObjectRequest
            {
                BucketName = GetBucketName(),
                Key = path
            },
            cancellationToken);

        return true;
    }

    public async Task<bool> ExistsAsync(
        string path,
        CancellationToken cancellationToken)
    {
        using var client = CreateClient();

        try
        {
            await client.GetObjectMetadataAsync(
                new GetObjectMetadataRequest
                {
                    BucketName = GetBucketName(),
                    Key = path
                },
                cancellationToken);

            return true;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    private AmazonS3Client CreateClient()
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.Endpoint) ||
            string.IsNullOrWhiteSpace(settings.Region) ||
            string.IsNullOrWhiteSpace(settings.BucketName) ||
            string.IsNullOrWhiteSpace(settings.KeyId) ||
            string.IsNullOrWhiteSpace(settings.ApplicationKey))
        {
            throw new InvalidOperationException(
                "Backblaze storage is not configured. Set the Backblaze configuration section.");
        }

        var config = new AmazonS3Config
        {
            ServiceURL = settings.Endpoint,
            AuthenticationRegion = settings.Region,
            ForcePathStyle = settings.ForcePathStyle,
            RetryMode = RequestRetryMode.Standard,
            MaxErrorRetry = 2
        };

        return new AmazonS3Client(
            new BasicAWSCredentials(settings.KeyId, settings.ApplicationKey),
            config);
    }

    private string GetBucketName()
    {
        var bucketName = options.Value.BucketName;

        if (string.IsNullOrWhiteSpace(bucketName))
        {
            throw new InvalidOperationException(
                "Backblaze bucket name is not configured.");
        }

        return bucketName;
    }
}
