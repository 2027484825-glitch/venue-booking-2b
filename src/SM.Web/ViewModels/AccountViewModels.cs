using System.ComponentModel.DataAnnotations;

namespace SM.Web.ViewModels;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "请输入用户名或邮箱。")]
    [Display(Name = "用户名或邮箱")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "请输入密码。")]
    [DataType(DataType.Password)]
    [Display(Name = "密码")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "记住我")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "请输入用户名。")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "用户名长度须为 3—50 个字符。")]
    [Display(Name = "用户名")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "请输入邮箱。")]
    [EmailAddress(ErrorMessage = "邮箱格式不正确。")]
    [Display(Name = "邮箱")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "请输入显示名。")]
    [StringLength(64, MinimumLength = 1, ErrorMessage = "显示名长度不正确。")]
    [Display(Name = "显示名")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "请输入密码。")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "密码至少 8 位。")]
    [DataType(DataType.Password)]
    [Display(Name = "密码")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "请再次输入密码。")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "两次输入的密码不一致。")]
    [Display(Name = "确认密码")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
