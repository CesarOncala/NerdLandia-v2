using FluentValidation;

namespace NerdLandia.Application.Users;

public static class UserRules
{
    public const int DisplayNameMin = 2;
    public const int DisplayNameMax = 60;
    public const int PasswordMin = 8;
    public const int PasswordMax = 128;
    public const int EmailMax = 256;
    public const int AvatarUrlMax = 500;

    public static bool IsValidDisplayName(string? value) =>
        value?.Trim().Length is >= DisplayNameMin and <= DisplayNameMax;

    public static bool IsValidAvatarUrl(string? value) =>
        string.IsNullOrWhiteSpace(value)
        || (value.Length <= AvatarUrlMax
            && Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp));
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.DisplayName)
            .Must(UserRules.IsValidDisplayName)
            .WithMessage($"O nome deve ter de {UserRules.DisplayNameMin} a {UserRules.DisplayNameMax} caracteres.")
            .OverridePropertyName("displayName");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Informe o e-mail.")
            .MaximumLength(UserRules.EmailMax).WithMessage("E-mail muito longo.")
            .EmailAddress().WithMessage("E-mail inválido.")
            .OverridePropertyName("email");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Informe a senha.")
            .MinimumLength(UserRules.PasswordMin).WithMessage($"A senha deve ter pelo menos {UserRules.PasswordMin} caracteres.")
            .MaximumLength(UserRules.PasswordMax).WithMessage($"A senha pode ter no máximo {UserRules.PasswordMax} caracteres.")
            .Must(p => p is not null && p.Any(char.IsLetter)).WithMessage("A senha deve conter pelo menos uma letra.")
            .Must(p => p is not null && p.Any(char.IsDigit)).WithMessage("A senha deve conter pelo menos um número.")
            .OverridePropertyName("password");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Informe o e-mail.").OverridePropertyName("email");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Informe a senha.").OverridePropertyName("password");
    }
}

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.DisplayName)
            .Must(UserRules.IsValidDisplayName)
            .WithMessage($"O nome deve ter de {UserRules.DisplayNameMin} a {UserRules.DisplayNameMax} caracteres.")
            .OverridePropertyName("displayName");

        RuleFor(x => x.AvatarUrl)
            .Must(UserRules.IsValidAvatarUrl)
            .WithMessage($"avatarUrl deve ser uma URL http(s) absoluta com até {UserRules.AvatarUrlMax} caracteres.")
            .OverridePropertyName("avatarUrl");
    }
}
