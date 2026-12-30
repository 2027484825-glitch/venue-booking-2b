using System.ComponentModel.DataAnnotations;
using SM.Application.DTOs;

namespace SM.Web.ViewModels;

public sealed class SwapCreateViewModel
{
    public IReadOnlyList<ReservationDto> MyReservations { get; set; } = Array.Empty<ReservationDto>();

    [Required(ErrorMessage = "请选择己方预约。")]
    [Display(Name = "己方预约")]
    public int SourceReservationId { get; set; }

    [Required(ErrorMessage = "请输入对方预约编号。")]
    [Range(1, int.MaxValue, ErrorMessage = "预约编号必须大于 0。")]
    [Display(Name = "对方预约编号")]
    public int TargetReservationId { get; set; }
}

public sealed class SwapMyViewModel
{
    public IReadOnlyList<SwapRequestDto> Requests { get; init; } = Array.Empty<SwapRequestDto>();
    public string CurrentUserId { get; init; } = string.Empty;
}
