namespace Raphael.Driver.DTOs
{
    // Copies of Raphael.Backend/Raphael.Shared/DTOs/Compliance/ComplianceDtos.cs (RE-065).
    // ⚠️ Manual copies: a field added there and not here is a field this app never sees.

    public class ComplianceDocumentTypeDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool ForVehicle { get; set; }
        public bool ForDriver { get; set; }
        public bool ForDispatcher { get; set; }
        public List<string> Slots { get; set; } = new();
        public bool IsRequired { get; set; }
        public int SortOrder { get; set; }
        /// <summary>RE-119: REQUIRED, OPTIONAL or NONE.</summary>
        public string ExpiryMode { get; set; } = "REQUIRED";
    }

    public class ComplianceDocumentDto
    {
        public int Id { get; set; }
        public int DocumentTypeId { get; set; }
        public string DocumentTypeCode { get; set; } = string.Empty;
        public string DocumentTypeName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public int SubjectId { get; set; }
        public string? SubjectName { get; set; }
        public DateTime ExpiresOn { get; set; }
        /// <summary>RE-119: it never expires; ExpiresOn is then 2099-12-31.</summary>
        public bool NoExpiry { get; set; }
        public string Status { get; set; } = string.Empty;
        public int DaysToExpiry { get; set; }
        public DateTime UploadedAtUtc { get; set; }
        public string? UploadedByName { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
        public string? ReviewedByName { get; set; }
        public string? RejectionReason { get; set; }
        public List<ComplianceDocumentFileDto> Files { get; set; } = new();
    }

    public class ComplianceDocumentFileDto
    {
        public int Id { get; set; }
        public string Slot { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
    }

    public class ComplianceItemDto
    {
        public ComplianceDocumentTypeDto Type { get; set; } = new();
        public ComplianceDocumentDto? Current { get; set; }
        public ComplianceDocumentDto? Latest { get; set; }
        /// <summary>RE-119: this one may be uploaded from the app (not Raphael's annual inspection).</summary>
        public bool CanUpload { get; set; }
    }

    public class ComplianceSubjectDto
    {
        public string Subject { get; set; } = string.Empty;
        public int SubjectId { get; set; }
        public string? SubjectName { get; set; }
        public bool CanUpload { get; set; }
        public List<ComplianceItemDto> Items { get; set; } = new();
    }

    public class MyComplianceDto
    {
        public ComplianceSubjectDto Driver { get; set; } = new();
        public ComplianceSubjectDto? Vehicle { get; set; }
        public int ExpiringCount { get; set; }
        public int RejectedCount { get; set; }
    }

    public class ComplianceDocumentCreateDto
    {
        public int DocumentTypeId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public int SubjectId { get; set; }
        public DateTime ExpiresOn { get; set; }
        /// <summary>RE-119: it has no expiry.</summary>
        public bool NoExpiry { get; set; }
    }
}
