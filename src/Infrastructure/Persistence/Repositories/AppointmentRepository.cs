using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Appointments;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class AppointmentRepository(ApplicationDbContext context)
    : IAppointmentRepository, IAppointmentQueries
{
    public async Task<IReadOnlyList<Appointment>> GetAll(
        PetId? petId,
        VeterinarianId? veterinarianId,
        AppointmentStatus? status,
        DateTime? scheduledAtFrom,
        DateTime? scheduledAtTo,
        int? durationMinutes,
        string? reason,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        DateTime? updatedAtFrom,
        DateTime? updatedAtTo,
        OwnerId? ownerId,
        CancellationToken cancellationToken)
    {
        IQueryable<Appointment> query = context.Appointments
            .AsNoTracking();

        if (petId is not null)
        {
            query = query.Where(x => x.PetId == petId);
        }

        if (veterinarianId is not null)
        {
            query = query.Where(x => x.VeterinarianId == veterinarianId);
        }

        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        if (scheduledAtFrom is not null)
        {
            var fromUtc = DateTime.SpecifyKind(
                scheduledAtFrom.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.ScheduledAt >= fromUtc);
        }

        if (scheduledAtTo is not null)
        {
            var toUtc = DateTime.SpecifyKind(
                scheduledAtTo.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.ScheduledAt <= toUtc);
        }

        if (durationMinutes is not null)
        {
            query = query.Where(x => x.DurationMinutes == durationMinutes);
        }

        if (!string.IsNullOrWhiteSpace(reason))
        {
            var reasonFilter = reason.Trim().ToLower();
            query = query.Where(x => x.Reason.ToLower().Contains(reasonFilter));
        }

        if (createdAtFrom is not null)
        {
            var fromUtc = DateTime.SpecifyKind(
                createdAtFrom.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.CreatedAt >= fromUtc);
        }

        if (createdAtTo is not null)
        {
            var toUtc = DateTime.SpecifyKind(
                createdAtTo.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.CreatedAt <= toUtc);
        }

        if (updatedAtFrom is not null)
        {
            var fromUtc = DateTime.SpecifyKind(
                updatedAtFrom.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.UpdatedAt != null && x.UpdatedAt >= fromUtc);
        }

        if (updatedAtTo is not null)
        {
            var toUtc = DateTime.SpecifyKind(
                updatedAtTo.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.UpdatedAt != null && x.UpdatedAt <= toUtc);
        }

        if (ownerId is not null)
        {
            query = query.Where(x => x.Pet != null && x.Pet.OwnerId == ownerId);
        }

        return await query
            .OrderBy(x => x.ScheduledAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Appointment>> GetById(
        AppointmentId id,
        CancellationToken cancellationToken)
    {
        var entity = await context.Appointments
            .Include(x => x.Pet)
            .Include(x => x.Veterinarian)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<Appointment>.None;
    }

    public async Task<Appointment> Add(
        Appointment appointment,
        CancellationToken cancellationToken)
    {
        context.Appointments.Add(appointment);
        await context.SaveChangesAsync(cancellationToken);
        await LoadReferencesAsync(appointment, cancellationToken);
        return appointment;
    }

    public async Task<Appointment> Update(
        Appointment appointment,
        CancellationToken cancellationToken)
    {
        context.Appointments.Update(appointment);
        await context.SaveChangesAsync(cancellationToken);
        await LoadReferencesAsync(appointment, cancellationToken);
        return appointment;
    }

    public async Task Delete(
        Appointment appointment,
        CancellationToken cancellationToken)
    {
        context.Appointments.Remove(appointment);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> HasConflict(
        VeterinarianId veterinarianId,
        DateTime start,
        DateTime end,
        AppointmentId? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        var startUtc = DateTime.SpecifyKind(start, DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(end, DateTimeKind.Utc);

        return await context.Appointments
            .AsNoTracking()
            .AnyAsync(
                x => x.VeterinarianId == veterinarianId &&
                     x.Status != AppointmentStatus.Cancelled &&
                     (excludedAppointmentId == null || x.Id != excludedAppointmentId) &&
                     x.ScheduledAt < endUtc &&
                     x.ScheduledAt.AddMinutes(x.DurationMinutes) > startUtc,
                cancellationToken);
    }

    private async Task LoadReferencesAsync(
        Appointment appointment,
        CancellationToken cancellationToken)
    {
        await context.Entry(appointment)
            .Reference(x => x.Pet)
            .LoadAsync(cancellationToken);
        await context.Entry(appointment)
            .Reference(x => x.Veterinarian)
            .LoadAsync(cancellationToken);
    }
}
