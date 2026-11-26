using Phineas.Application.Common.Models;
using Phineas.Domain.Enums;

namespace Phineas.Application.Announcements.DTOs;

public sealed record AnnouncementSearchCriteria(AnnouncementStatus? Status, Guid? VehicleId, PageRequest Page);