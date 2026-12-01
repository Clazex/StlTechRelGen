using System.Collections.Concurrent;

using CWTools.Games;

using HarmonyLib;

namespace StlTechRelGen.Utils;

internal static class CWToolsHooks {
	private static readonly Lazy<Harmony> harmony = new(() =>
		Harmony.CreateAndPatchAll(
		typeof(CWToolsHooks),
		$"{nameof(StlTechRelGen)}.{nameof(CWToolsHooks)}"
		)
	);

	internal static void Init() => _ = harmony.Value;

	internal static Action? OnProgress;

#pragma warning disable IDE0051 // Remove unused private members

	[HarmonyPatch(typeof(ResourceManager<SECData>), "updateFiles")]
	[HarmonyPatch(typeof(LocalisationManager<SECData>), "updateAllLocalisationSources")]
	[HarmonyPatch(typeof(LocalisationManager<SECData>), "updateProcessedLocalisation")]
	[HarmonyPostfix]
	private static void Progression() =>
		OnProgress?.Invoke();

	// CWTools' script parser cannot handle Stellaris "optional scope"
	// keys (`ideology? = { ... }`, `space_owner? = { ... }`, `ruler? = ...`):
	// '?' is a value character in SharedParsers, not an identifier
	// character. Parsing fails at the first one, and
	// ResourceManager.parseEntity discards the *entire file*, silently
	// dropping every technology it defines.
	//
	// Stripping every '?' is safe for this tool, which only consumes
	// technology ids and a few of their fields (area, tier, category,
	// levels, is_dangerous, is_rare, prerequisites, technology_swap.name),
	// authority `localization_postfix`, and numeric scripted variables —
	// none of those can contain '?'.
	//
	// The substitution is applied to the parser input only; files on disk
	// are left untouched.
	//
	// NOTE: CKParser.parseString itself cannot be detoured by HarmonyX on
	// this runtime (InvalidProgramException), so the hook is placed on
	// ResourceManager.parseFileInner, the single place every script file
	// is handed to the parser (ResourceManager.fs:417).
	[HarmonyPatch(typeof(ResourceManager<SECData>), "parseFileInner")]
	[HarmonyPrefix]
	private static void NormalizeQuestionMarks(ref string filetext) =>
		filetext = filetext.Replace("?", string.Empty);

#pragma warning restore IDE0051 // Remove unused private members
}
