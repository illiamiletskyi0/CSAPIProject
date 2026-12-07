using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Appointments;
using Domain.MedicalRecords;
using Domain.Owners;
using Domain.Pets;
using Domain.Veterinarians;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class MedicalRecordRepository(ApplicationDbContext context)
    : IMedicalRecordRepository, IMedicalRecordQueries
{
    public async Task<IReadOnlyList<MedicalRecord>> GetAll(
        PetId? petId,
        AppointmentId? appointmentId,
        VeterinarianId? veterinarianId,
        MedicalRecordType? type,
        string? title,
        DateTime? recordedAtFrom,
        DateTime? recordedAtTo,
        DateTime? nextDueAtFrom,
        DateTime? nextDueAtTo,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        DateTime? updatedAtFrom,
        DateTime? updatedAtTo,
        OwnerId? ownerId,
        CancellationToken cancellationToken)
    {
        IQueryable<MedicalRecord> query = context.MedicalRecords
            .AsNoTracking();

        if (petId is not null)
        {
            query = query.Where(x => x.PetId == petId);
        }

        if (appointmentId is not null)
        {
            query = query.Where(x => x.AppointmentId == appointmentId);
        }

        if (veterinarianId is not null)
        {
            query = query.Where(x => x.VeterinarianId == veterinarianId);
        }

        if (type is not null)
        {
            query = query.Where(x => x.Type == type);
        }

        if (!string.IsNullOrWhiteSpace(title))
        {
            var titleFilter = title.Trim().ToLower();
            query = query.Where(x => x.Title.ToLower().Contains(titleFilter));
        }

        if (recordedAtFrom is not null)
        {
            var fromUtc = DateTime.SpecifyKind(
                recordedAtFrom.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.RecordedAt >= fromUtc);
        }

        if (recordedAtTo is not null)
        {
            var toUtc = DateTime.SpecifyKind(
                recordedAtTo.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.RecordedAt <= toUtc);
        }

        if (nextDueAtFrom is not null)
        {
            var fromUtc = DateTime.SpecifyKind(
                nextDueAtFrom.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.NextDueAt != null && x.NextDueAt >= fromUtc);
        }

        if (nextDueAtTo is not null)
        {
            var toUtc = DateTime.SpecifyKind(
                nextDueAtTo.Value,
                DateTimeKind.Utc);
            query = query.Where(x => x.NextDueAt != null && x.NextDueAt <= toUtc);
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
            .OrderByDescending(x => x.RecordedAt)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<MedicalRecord>> GetById(
        MedicalRecordId id,
        CancellationToken cancellationToken)
    {
        var entity = await context.MedicalRecords
            .Include(x => x.Pet)
            .Include(x => x.Veterinarian)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<MedicalRecord>.None;
    }

    public async Task<bool> AnyForVeterinarian(
        VeterinarianId veterinarianId,
        CancellationToken cancellationToken)
    {
        return await context.MedicalRecords
            .AsNoTracking()
            .AnyAsync(x => x.VeterinarianId == veterinarianId, cancellationToken);
    }

    public async Task<MedicalRecord> Add(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken)
    {
        context.MedicalRecords.Add(medicalRecord);
        await context.SaveChangesAsync(cancellationToken);
        await LoadReferencesAsync(medicalRecord, cancellationToken);
        return medicalRecord;
    }

    public async Task<MedicalRecord> Update(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken)
    {
        context.MedicalRecords.Update(medicalRecord);
        await context.SaveChangesAsync(cancellationToken);
        await LoadReferencesAsync(medicalRecord, cancellationToken);
        return medicalRecord;
    }

    public async Task Delete(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken)
    {
        context.MedicalRecords.Remove(medicalRecord);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task LoadReferencesAsync(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken)
    {
        if (medicalRecord.Pet is null || medicalRecord.Pet.Id != medicalRecord.PetId)
        {
            var pet = await context.Pets
                .FirstOrDefaultAsync(x => x.Id == medicalRecord.PetId, cancellationToken);

            if (pet is not null)
            {
                context.Entry(medicalRecord)
                    .Reference(x => x.Pet)
                    .CurrentValue = pet;
            }
        }

        if (medicalRecord.Veterinarian is null ||
            medicalRecord.Veterinarian.Id != medicalRecord.VeterinarianId)
        {
            var veterinarian = await context.Veterinarians
                .FirstOrDefaultAsync(
                    x => x.Id == medicalRecord.VeterinarianId,
                    cancellationToken);

            if (veterinarian is not null)
            {
                context.Entry(medicalRecord)
                    .Reference(x => x.Veterinarian)
                    .CurrentValue = veterinarian;
            }
        }
    }
}
