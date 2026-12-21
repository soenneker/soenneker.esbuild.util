using Soenneker.Esbuild.Util.Dtos;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace Soenneker.Esbuild.Util;

internal static class EsbuildArguments
{
    internal static List<string> Build(EsbuildBuildOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Stdin != null && options.EntryPoints is { Length: > 0 })
            throw new ArgumentException("Specify entry points or stdin, not both.", nameof(options));
        var result = new List<string>();
        if (options.Bundle == true)
            result.Add("--bundle");
        Add(result, options.Splitting, "--splitting", "--splitting=false");
        Add(result, options.PreserveSymlinks, "--preserve-symlinks", "--preserve-symlinks=false");
        Add(result, options.AllowOverwrite, "--allow-overwrite", "--allow-overwrite=false");
        Add(result, "metafile", options.Metafile);
        Add(result, "outfile", options.Outfile);
        Add(result, "outdir", options.Outdir);
        Add(result, "outbase", options.Outbase);
        Add(result, "public-path", options.PublicPath);
        Add(result, "asset-names", options.AssetNames);
        Add(result, "chunk-names", options.ChunkNames);
        Add(result, "entry-names", options.EntryNames);
        Add(result, "global-name", options.GlobalName);
        Add(result, "tsconfig", options.Tsconfig);
        Add(result, "packages", options.Packages);
        Add(result, "external", options.External, repeat: true);
        Add(result, "inject", options.Inject, repeat: true);
        Add(result, "main-fields", options.MainFields);
        Add(result, "conditions", options.Conditions);
        Add(result, "resolve-extensions", options.ResolveExtensions);
        Add(result, "loader", options.Loader);
        Add(result, "alias", options.Alias);
        Add(result, "out-extension", options.OutExtension);
        Add(result, "banner", options.Banner);
        Add(result, "footer", options.Footer);
        AddCommon(result, options);
        if (options.Stdin is { } stdin)
        {
            Add(result, "loader", stdin.Loader);
            Add(result, "sourcefile", stdin.Sourcefile);
        }
        if (options.AdditionalArguments != null) result.AddRange(options.AdditionalArguments);
        if (options.EntryPoints != null)
            foreach (string entry in options.EntryPoints)
            {
                // A filename beginning with '-' must not become a CLI flag.
                result.Add(entry.StartsWith('-') ? "./" + entry : entry);
            }
        return result;
    }

    internal static List<string> Transform(EsbuildTransformOptions options)
    {
        var result = new List<string>();
        Add(result, "loader", options.Loader);
        Add(result, "banner", options.Banner);
        Add(result, "footer", options.Footer);
        AddCommon(result, options);
        if (options.AdditionalArguments != null) result.AddRange(options.AdditionalArguments);
        return result;
    }

    private static void AddCommon(List<string> result, EsbuildCommonOptions options)
    {
        Add(result, options.Minify, "--minify", "--minify=false");
        Add(result, options.MinifyWhitespace, "--minify-whitespace", "--minify-whitespace=false");
        Add(result, options.MinifyIdentifiers, "--minify-identifiers", "--minify-identifiers=false");
        Add(result, options.MinifySyntax, "--minify-syntax", "--minify-syntax=false");
        Add(result, options.KeepNames, "--keep-names", "--keep-names=false");
        Add(result, options.TreeShaking, "--tree-shaking=true", "--tree-shaking=false");
        Add(result, options.IgnoreAnnotations, "--ignore-annotations", "--ignore-annotations=false");
        Add(result, options.SourcesContent, "--sources-content=true", "--sources-content=false");
        Add(result, options.JsxDev, "--jsx-dev", "--jsx-dev=false");
        Add(result, options.JsxSideEffects, "--jsx-side-effects", "--jsx-side-effects=false");
        Add(result, options.MangleQuoted, "--mangle-quoted=true", "--mangle-quoted=false");
        Add(result, options.Color, "--color=true", "--color=false");
        Add(result, "format", options.Format);
        Add(result, "platform", options.Platform);
        Add(result, "charset", options.Charset);
        Add(result, "legal-comments", options.LegalComments);
        Add(result, "source-root", options.SourceRoot);
        Add(result, "sourcefile", options.Sourcefile);
        Add(result, "jsx", options.Jsx);
        Add(result, "jsx-factory", options.JsxFactory);
        Add(result, "jsx-fragment", options.JsxFragment);
        Add(result, "jsx-import-source", options.JsxImportSource);
        Add(result, "mangle-props", options.MangleProps);
        Add(result, "reserve-props", options.ReserveProps);
        Add(result, "log-level", options.LogLevel);
        Add(result, "line-limit", options.LineLimit);
        Add(result, "log-limit", options.LogLimit);
        Add(result, "target", options.Target);
        Add(result, "drop", options.Drop, repeat: true);
        Add(result, "drop-labels", options.DropLabels);
        Add(result, "pure", options.Pure, repeat: true);
        Add(result, "abs-paths", options.AbsPaths);
        Add(result, "define", options.Define);
        Add(result, "log-override", options.LogOverride);
        if (options.Supported is { } supported)
        {
            foreach (var pair in supported)
                result.Add($"--supported:{pair.Key}={(pair.Value ? "true" : "false")}");
        }
        Add(result, "sourcemap", options.Sourcemap);
        if (options.TsconfigRaw is { } raw)
            AddTsconfig(result, raw);
        Add(result, "mangle-cache", options.MangleCache);
    }

    private static void Add(List<string> arguments, bool? value, string enabled, string disabled)
    {
        if (value.HasValue)
            arguments.Add(value.Value ? enabled : disabled);
    }

    private static void Add(List<string> arguments, string flag, int? value)
    {
        if (value.HasValue)
            arguments.Add(string.Create(CultureInfo.InvariantCulture, $"--{flag}={value.Value}"));
    }

    private static void Add(List<string> arguments, string flag, string[]? values, bool repeat = false)
    {
        if (values == null)
            return;
        if (!repeat)
        {
            if (values.Length <= 1)
            {
                Add(arguments, flag, values.Length == 0 ? string.Empty : values[0] ?? string.Empty);
                return;
            }

            int length = checked(flag.Length + 3 + values.Length - 1);
            foreach (string value in values)
                length = checked(length + (value?.Length ?? 0));

            arguments.Add(string.Create(length, (flag, values), static (destination, state) =>
            {
                "--".CopyTo(destination);
                state.flag.CopyTo(destination[2..]);
                int offset = state.flag.Length + 2;
                for (int i = 0; i < state.values.Length; i++)
                {
                    destination[offset++] = i == 0 ? '=' : ',';
                    ReadOnlySpan<char> text = state.values[i];
                    text.CopyTo(destination[offset..]);
                    offset += text.Length;
                }
            }));
            return;
        }

        foreach (string value in values)
            arguments.Add($"--{flag}:{value}");
    }

    private static void Add(List<string> arguments, string flag, Dictionary<string, string>? values)
    {
        if (values == null)
            return;
        foreach (var pair in values)
            arguments.Add($"--{flag}:{pair.Key}={pair.Value ?? "null"}");
    }

    private static void AddTsconfig(List<string> arguments, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Null:
                return;
            case JsonValueKind.String:
                Add(arguments, "tsconfig-raw", value.GetString());
                return;
            case JsonValueKind.True:
                arguments.Add("--tsconfig-raw");
                return;
            case JsonValueKind.Array:
                var items = new string[value.GetArrayLength()];
                int index = 0;
                foreach (JsonElement item in value.EnumerateArray())
                    items[index++] = item.GetString()!;
                Add(arguments, "tsconfig-raw", items);
                return;
            default:
                Add(arguments, "tsconfig-raw", JsonSerializer.Serialize(value, EsbuildJsonContext.Default.JsonElement));
                return;
        }
    }

    internal static void Add(List<string> arguments, string flag, string? value)
    {
        if (value != null) arguments.Add($"--{flag}={value}");
    }
}
