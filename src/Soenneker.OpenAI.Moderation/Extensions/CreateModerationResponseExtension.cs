using System;
using System.Collections.Generic;
using System.Linq;
using Soenneker.OpenAI.Moderation.Constants;
using Soenneker.OpenAI.OpenApiClient.Models;
using OpenAIModerationCategoryNames = Soenneker.OpenAI.Moderation.Enums.OpenAIModerationCategoryNames;

namespace Soenneker.OpenAI.Moderation.Extensions;

/// <summary>
/// Convenience helpers for OpenAI moderation response models.
/// </summary>
public static class CreateModerationResponseExtension
{
    /// <summary>
    /// Determines whether any moderation result in the response is flagged.
    /// </summary>
    /// <param name="response">The moderation response to inspect.</param>
    /// <returns><see langword="true"/> when any result is flagged; otherwise <see langword="false"/>.</returns>
    public static bool IsFlagged(this CreateModerationResponse? response)
    {
        return response?.Results?.Any(result => result.Flagged == true) == true;
    }

    /// <summary>
    /// Gets the first flagged moderation result from a response.
    /// </summary>
    /// <param name="response">The moderation response to inspect.</param>
    /// <returns>The first flagged result, or <see langword="null"/> when no result is flagged.</returns>
    public static CreateModerationResponseResultsItem? GetFirstFlaggedResult(this CreateModerationResponse? response)
    {
        return response?.Results?.FirstOrDefault(result => result.Flagged == true);
    }

    /// <summary>
    /// Gets the first flagged category from a moderation response.
    /// </summary>
    /// <param name="response">The moderation response to inspect.</param>
    /// <returns>The first flagged category, or <see langword="null"/> when no category is flagged.</returns>
    public static OpenAIModerationCategoryNames? GetFirstFlaggedCategory(this CreateModerationResponse? response)
    {
        return response.GetFirstFlaggedResult()?.GetFirstFlaggedCategory();
    }

    /// <summary>
    /// Gets the string value of the first flagged category from a moderation response.
    /// </summary>
    /// <param name="response">The moderation response to inspect.</param>
    /// <returns>The first flagged category value, or <see langword="null"/> when no category is flagged.</returns>
    public static string? GetFirstFlaggedCategoryValue(this CreateModerationResponse? response)
    {
        return response.GetFirstFlaggedCategory()?.Value;
    }

    /// <summary>
    /// Gets the first flagged category from a moderation result.
    /// </summary>
    /// <param name="result">The moderation result to inspect.</param>
    /// <returns>The first flagged category, or <see langword="null"/> when no category is flagged.</returns>
    public static OpenAIModerationCategoryNames? GetFirstFlaggedCategory(this CreateModerationResponseResultsItem? result)
    {
        CreateModerationResponseResultsItemCategories? categories = result?.Categories;
        if (categories is null)
            return null;

        if (categories.Harassment == true)
            return OpenAIModerationCategoryNames.Harassment;

        if (categories.HarassmentThreatening == true)
            return OpenAIModerationCategoryNames.HarassmentThreatening;

        if (categories.Hate == true)
            return OpenAIModerationCategoryNames.Hate;

        if (categories.HateThreatening == true)
            return OpenAIModerationCategoryNames.HateThreatening;

        if (categories.Illicit == true)
            return OpenAIModerationCategoryNames.Illicit;

        if (categories.IllicitViolent == true)
            return OpenAIModerationCategoryNames.IllicitViolent;

        if (categories.SelfHarm == true)
            return OpenAIModerationCategoryNames.SelfHarm;

        if (categories.SelfHarmIntent == true)
            return OpenAIModerationCategoryNames.SelfHarmIntent;

        if (categories.SelfHarmInstructions == true)
            return OpenAIModerationCategoryNames.SelfHarmInstructions;

        if (categories.Sexual == true)
            return OpenAIModerationCategoryNames.Sexual;

        if (categories.SexualMinors == true)
            return OpenAIModerationCategoryNames.SexualMinors;

        if (categories.Violence == true)
            return OpenAIModerationCategoryNames.Violence;

        if (categories.ViolenceGraphic == true)
            return OpenAIModerationCategoryNames.ViolenceGraphic;

        return null;
    }

    /// <summary>
    /// Gets the string value of the first flagged category from a moderation result.
    /// </summary>
    /// <param name="result">The moderation result to inspect.</param>
    /// <returns>The first flagged category value, or <see langword="null"/> when no category is flagged.</returns>
    public static string? GetFirstFlaggedCategoryValue(this CreateModerationResponseResultsItem? result)
    {
        return result.GetFirstFlaggedCategory()?.Value;
    }

    /// <summary>
    /// Gets all flagged categories across every result in a moderation response.
    /// </summary>
    /// <param name="response">The moderation response to inspect.</param>
    /// <returns>A list of distinct flagged categories.</returns>
    public static IReadOnlyList<OpenAIModerationCategoryNames> GetFlaggedCategories(this CreateModerationResponse? response)
    {
        return Collect(response, static category => category);
    }

    /// <summary>
    /// Gets all flagged category string values across every result in a moderation response.
    /// </summary>
    /// <param name="response">The moderation response to inspect.</param>
    /// <returns>A list of distinct flagged category values.</returns>
    public static IReadOnlyList<string> GetFlaggedCategoryValues(this CreateModerationResponse? response)
    {
        return Collect(response, static category => category.Value);
    }

    /// <summary>
    /// Gets all flagged categories from a moderation result.
    /// </summary>
    /// <param name="result">The moderation result to inspect.</param>
    /// <returns>A list of flagged categories.</returns>
    public static IReadOnlyList<OpenAIModerationCategoryNames> GetFlaggedCategories(this CreateModerationResponseResultsItem? result)
    {
        return Collect(result, static category => category);
    }

    /// <summary>
    /// Gets all flagged category string values from a moderation result.
    /// </summary>
    /// <param name="result">The moderation result to inspect.</param>
    /// <returns>A list of flagged category values.</returns>
    public static IReadOnlyList<string> GetFlaggedCategoryValues(this CreateModerationResponseResultsItem? result)
    {
        return Collect(result, static category => category.Value);
    }

    private static IReadOnlyList<T> Collect<T>(CreateModerationResponse? response, Func<OpenAIModerationCategoryNames, T> select)
    {
        if (response?.Results is not { Count: > 0 } results)
            return [];

        List<T>? values = null;
        int seen = 0;
        foreach (var result in results)
            AppendCategories(result?.Categories, select, ref values, ref seen);

        return values is null ? [] : values;
    }

    private static IReadOnlyList<T> Collect<T>(CreateModerationResponseResultsItem? result, Func<OpenAIModerationCategoryNames, T> select)
    {
        List<T>? values = null;
        int seen = 0;
        AppendCategories(result?.Categories, select, ref values, ref seen);
        return values is null ? [] : values;
    }

    private static void AppendCategories<T>(CreateModerationResponseResultsItemCategories? categories,
        Func<OpenAIModerationCategoryNames, T> select, ref List<T>? values, ref int seen)
    {
        if (categories is null)
            return;

        // One bit per category preserves first-seen order across results without a separate set.
        if (categories.Harassment == true)
            AddOnce(1 << 0, OpenAIModerationCategoryNames.Harassment, select, ref values, ref seen);
        if (categories.HarassmentThreatening == true)
            AddOnce(1 << 1, OpenAIModerationCategoryNames.HarassmentThreatening, select, ref values, ref seen);
        if (categories.Hate == true)
            AddOnce(1 << 2, OpenAIModerationCategoryNames.Hate, select, ref values, ref seen);
        if (categories.HateThreatening == true)
            AddOnce(1 << 3, OpenAIModerationCategoryNames.HateThreatening, select, ref values, ref seen);
        if (categories.Illicit == true)
            AddOnce(1 << 4, OpenAIModerationCategoryNames.Illicit, select, ref values, ref seen);
        if (categories.IllicitViolent == true)
            AddOnce(1 << 5, OpenAIModerationCategoryNames.IllicitViolent, select, ref values, ref seen);
        if (categories.SelfHarm == true)
            AddOnce(1 << 6, OpenAIModerationCategoryNames.SelfHarm, select, ref values, ref seen);
        if (categories.SelfHarmIntent == true)
            AddOnce(1 << 7, OpenAIModerationCategoryNames.SelfHarmIntent, select, ref values, ref seen);
        if (categories.SelfHarmInstructions == true)
            AddOnce(1 << 8, OpenAIModerationCategoryNames.SelfHarmInstructions, select, ref values, ref seen);
        if (categories.Sexual == true)
            AddOnce(1 << 9, OpenAIModerationCategoryNames.Sexual, select, ref values, ref seen);
        if (categories.SexualMinors == true)
            AddOnce(1 << 10, OpenAIModerationCategoryNames.SexualMinors, select, ref values, ref seen);
        if (categories.Violence == true)
            AddOnce(1 << 11, OpenAIModerationCategoryNames.Violence, select, ref values, ref seen);
        if (categories.ViolenceGraphic == true)
            AddOnce(1 << 12, OpenAIModerationCategoryNames.ViolenceGraphic, select, ref values, ref seen);
    }

    private static void AddOnce<T>(int bit, OpenAIModerationCategoryNames category, Func<OpenAIModerationCategoryNames, T> select,
        ref List<T>? values, ref int seen)
    {
        if ((seen & bit) != 0)
            return;

        seen |= bit;
        (values ??= []).Add(select(category));
    }
}
