namespace Teatime.Configuration;

/// <param name="KeysPath">Folder for the session keys; unset leaves them where ASP.NET Core puts them, which a recreated container loses.</param>
public sealed record AltchaOptions(bool Enabled = false, double SessionHours = 24, string? KeysPath = null);
