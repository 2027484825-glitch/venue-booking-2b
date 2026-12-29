using System.ComponentModel.DataAnnotations;
using SM.Application.DTOs;

namespace SM.Web.ViewModels;

public sealed class VenueListViewModel
{
    public IReadOnlyList<VenueDto> Venues { get; init; } = Array.Empty<VenueDto>();
}

public sealed class VenueDetailsViewModel
{
    public VenueDto Venue { get; init; } = null!;
    public DateTime Date { get; init; }
    public IReadOnlyList<VenueSlotDto> Slots { get; init; } = Array.Empty<VenueSlotDto>();
}

public sealed class VenueFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "请输入场地名称。")]
    [StringLength(100, ErrorMessage = "场地名称不能超过 100 个字符。")]
    [Display(Name = "场地名称")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "请输入场地类型。")]
    [StringLength(50, ErrorMessage = "场地类型不能超过 50 个字符。")]
    [Display(Name = "场地类型")]
    public string Type { get; set; } = string.Empty;

    [Required(ErrorMessage = "请输入场地位置。")]
    [StringLength(200, ErrorMessage = "场地位置不能超过 200 个字符。")]
    [Display(Name = "场地位置")]
    public string Location { get; set; } = string.Empty;
}
