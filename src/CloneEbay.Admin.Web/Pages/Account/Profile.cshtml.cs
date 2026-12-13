using CloneEbay.Admin.BusinessObjects.DTOs;
using CloneEbay.Admin.Services.Interfaces;
using CloneEbay.Admin.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace CloneEbay.Admin.Web.Pages.Account;

public class ProfileModel : BaseAdminPageModel
{
    private readonly IAuthAdminService _authService;
    private readonly IWebHostEnvironment _env;

    public ProfileModel(IAuthAdminService authService, IWebHostEnvironment env)
    {
        _authService = authService;
        _env = env;
    }

    public AdminProfileDto? Profile { get; set; }

    [BindProperty] public string Username { get; set; } = string.Empty;
    [BindProperty] public string? AvatarUrl { get; set; }
    [BindProperty] public IFormFile? AvatarFile { get; set; }

    [BindProperty] public string CurrentPassword { get; set; } = string.Empty;
    [BindProperty] public string NewPassword { get; set; } = string.Empty;
    [BindProperty] public string ConfirmPassword { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        Profile = await _authService.GetProfileAsync(CurrentAdminId);
        if (Profile == null) return RedirectToPage("/Account/Login");

        Username = Profile.Username;
        AvatarUrl = Profile.AvatarUrl;
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateProfileAsync()
    {
        var avatarUrl = AvatarUrl;
        if (AvatarFile != null && AvatarFile.Length > 0)
        {
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".gif", ".webp"
            };
            var ext = Path.GetExtension(AvatarFile.FileName);
            if (!allowed.Contains(ext))
            {
                SetFeedback(ServiceResult.Fail("File ?nh kh?ng h?p l?. Ch? ch?p nh?n: jpg, jpeg, png, gif, webp."));
                Profile = await _authService.GetProfileAsync(CurrentAdminId);
                return Page();
            }
            if (AvatarFile.Length > 2 * 1024 * 1024)
            {
                SetFeedback(ServiceResult.Fail("?nh t?i ?a 2MB."));
                Profile = await _authService.GetProfileAsync(CurrentAdminId);
                return Page();
            }

            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(uploadsDir);
            var fileName = $"admin_{CurrentAdminId}_{DateTime.UtcNow:yyyyMMddHHmmssfff}{ext.ToLowerInvariant()}";
            var filePath = Path.Combine(uploadsDir, fileName);
            await using (var stream = System.IO.File.Create(filePath))
            {
                await AvatarFile.CopyToAsync(stream);
            }
            avatarUrl = $"/uploads/avatars/{fileName}";
        }

        var result = await _authService.UpdateProfileAsync(CurrentAdminId, Username, avatarUrl, ClientIp);
        if (result.Success)
            return RedirectWithFeedback(result);

        SetFeedback(result);
        Profile = await _authService.GetProfileAsync(CurrentAdminId);
        return Page();
    }

    public async Task<IActionResult> OnPostChangePasswordAsync()
    {
        var result = await _authService.ChangePasswordAsync(CurrentAdminId, CurrentPassword, NewPassword, ConfirmPassword, ClientIp);
        if (result.Success)
            return RedirectWithFeedback(result);

        SetFeedback(result);
        Profile = await _authService.GetProfileAsync(CurrentAdminId);
        if (Profile != null)
        {
            if (string.IsNullOrWhiteSpace(Username)) Username = Profile.Username;
            if (string.IsNullOrWhiteSpace(AvatarUrl)) AvatarUrl = Profile.AvatarUrl;
        }
        return Page();
    }
}
