namespace HugoUtils.Core.Updates;

/// <summary>
/// New version of the application.
/// </summary>
/// <param name="Version">Version number.</param>
/// <param name="Installer">Address of the installer.</param>
/// <param name="Sha256">SHA-256 hash of the installer, in hexadecimal.</param>
public sealed record AppUpdate(Version Version, Uri Installer, string Sha256);
