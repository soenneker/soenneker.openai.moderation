using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Kiota.Abstractions.Serialization;
using Microsoft.Kiota.Serialization.Json;
using Soenneker.OpenAI.Moderation.Abstract;
using Soenneker.OpenAI.Moderation.Constants;
using Soenneker.OpenAI.Moderation.Options;
using Soenneker.OpenAI.OpenApiClient;
using Soenneker.OpenAI.OpenApiClient.Models;
using Soenneker.OpenAI.OpenApiClientUtil.Abstract;

namespace Soenneker.OpenAI.Moderation;

/// <inheritdoc cref="IOpenAIModerationUtil" />
public sealed class OpenAIModerationUtil : IOpenAIModerationUtil
{
    private readonly IOpenAIOpenApiClientUtil _clientUtil;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenAIModerationUtil"/> class.
    /// </summary>
    /// <param name="clientUtil">The OpenAI OpenAPI client provider.</param>
    /// <param name="configuration">The application configuration used for default moderation options.</param>
    public OpenAIModerationUtil(IOpenAIOpenApiClientUtil clientUtil, IConfiguration configuration)
    {
        _clientUtil = clientUtil;
        _configuration = configuration;
    }

    public ValueTask<CreateModerationResponse?> Moderate(string input, CancellationToken cancellationToken = default)
    {
        return Moderate(input, OpenAIModerationOptions.FromConfiguration(_configuration), cancellationToken);
    }

    public ValueTask<CreateModerationResponse?> Moderate(string input, OpenAIModerationOptions options,
        CancellationToken cancellationToken = default)
    {
        return Moderate([input], options, cancellationToken);
    }

    public ValueTask<CreateModerationResponse?> Moderate(IReadOnlyList<string> inputs,
        CancellationToken cancellationToken = default)
    {
        return Moderate(inputs, OpenAIModerationOptions.FromConfiguration(_configuration), cancellationToken);
    }

    public async ValueTask<CreateModerationResponse?> Moderate(IReadOnlyList<string> inputs,
        OpenAIModerationOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(options);

        if (!options.Enabled)
            return null;

        if (inputs.Count == 0 || inputs.All(string.IsNullOrWhiteSpace))
            return null;

        OpenAIOpenApiClient client = await _clientUtil.Get(cancellationToken);

        CreateModeration200Response? response = await client.Moderations.PostAsync(new CreateModerationRequest
        {
            Input = ToInput(inputs),
            Model = string.IsNullOrWhiteSpace(options.Model) ? OpenAIModerationDefaults.Model : options.Model
        }, cancellationToken: cancellationToken);

        // Kiota can leave the response untyped because both moderation schemas share the same top-level fields.
        if (response?.UnrecognizedValue is not UntypedObject raw)
            return response?.CreateModerationResponse;

        using var writer = new JsonSerializationWriter();
        writer.WriteObjectValue(null, raw);
        using Stream content = writer.GetSerializedContent();
        IParseNode node = await new JsonParseNodeFactory().GetRootParseNodeAsync("application/json", content, cancellationToken);
        return node.GetObjectValue(CreateModerationResponse.CreateFromDiscriminatorValue);
    }

    /// <summary>
    /// Converts text inputs to the generated OpenAI moderation request input wrapper.
    /// </summary>
    /// <param name="inputs">The text inputs to convert.</param>
    /// <returns>The generated request input wrapper.</returns>
    private static CreateModerationRequestInput ToInput(IReadOnlyList<string> inputs)
    {
        if (inputs.Count == 1)
        {
            return new CreateModerationRequestInput
            {
                CreateModerationRequestInputString = inputs[0]
            };
        }

        return new CreateModerationRequestInput
        {
            String = inputs.ToList()
        };
    }
}
