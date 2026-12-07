using Domain.MedicalRecords;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IMedicalRecordRepository
{
    Task<Option<MedicalRecord>> GetById(
        MedicalRecordId id,
        CancellationToken cancellationToken);

    Task<MedicalRecord> Add(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken);

    Task<MedicalRecord> Update(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken);

    Task Delete(
        MedicalRecord medicalRecord,
        CancellationToken cancellationToken);
}
