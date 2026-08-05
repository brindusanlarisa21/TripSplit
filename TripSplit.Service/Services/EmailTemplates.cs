namespace TripSplit.Service.Services;

/// <summary>
/// Plain, inline-styled HTML — mail clients ignore stylesheets and most of
/// modern CSS, so the markup stays deliberately old-fashioned.
/// </summary>
public static class EmailTemplates
{
    private const string Ink = "#0b1a30";
    private const string Blue = "#1f6feb";
    private const string Muted = "#6b7280";

    private static string Wrap(string heading, string body, string? buttonLabel = null, string? buttonUrl = null) => $"""
        <div style="background:#f2f6fb;padding:32px 16px;font-family:Arial,Helvetica,sans-serif;">
          <div style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:12px;padding:32px;">
            <div style="font-size:20px;font-weight:bold;color:{Ink};margin-bottom:20px;">TripSplit</div>
            <div style="font-size:22px;font-weight:bold;color:{Ink};margin-bottom:14px;">{heading}</div>
            <div style="font-size:15px;line-height:1.6;color:{Ink};">{body}</div>
            {(buttonUrl is null ? "" : $"""
            <div style="margin:26px 0;">
              <a href="{buttonUrl}" style="display:inline-block;background:{Blue};color:#ffffff;text-decoration:none;padding:13px 22px;border-radius:999px;font-weight:bold;font-size:15px;">{buttonLabel}</a>
            </div>
            <div style="font-size:12px;line-height:1.5;color:{Muted};">
              Dacă butonul nu funcționează, copiază adresa în browser:<br>
              <span style="word-break:break-all;">{buttonUrl}</span>
            </div>
            """)}
          </div>
          <div style="max-width:520px;margin:14px auto 0;font-size:12px;color:{Muted};text-align:center;">
            Ai primit acest mesaj pentru că cineva a folosit adresa ta pe TripSplit.
          </div>
        </div>
        """;

    public static string PasswordReset(string name, string url) => Wrap(
        "Resetare parolă",
        $"Salut, {name}. Ai cerut o parolă nouă. Apasă butonul de mai jos ca să o setezi. " +
        "Linkul expiră într-o oră.<br><br>Dacă nu tu ai cerut asta, ignoră mesajul — parola rămâne neschimbată.",
        "Setează o parolă nouă", url);

    public static string EmailVerification(string name, string url) => Wrap(
        "Confirmă-ți adresa",
        $"Bine ai venit, {name}. Mai e un pas: confirmă că adresa aceasta îți aparține. " +
        "Linkul expiră în 48 de ore.",
        "Confirmă adresa", url);
}
