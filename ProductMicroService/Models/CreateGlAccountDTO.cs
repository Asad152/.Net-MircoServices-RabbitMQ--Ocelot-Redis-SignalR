namespace ProductMicroService.Models
{
    public class CreateGlAccountDTO
    {
        public string Glcode { get; set; } = null!;
        public string AccountName { get; set; } = null!;
        public Guid AccountTypeProfileId { get; set; }
        public Guid? ParentId { get; set; }
        public Guid? TenantId { get; set; }
        public Guid? TagProfileId { get; set; }
        public bool? IsDetailAccountUsage { get; set; }
        public bool? IsCrossingAccount { get; set; }
        public bool? ManualEntriesAllowed { get; set; }
        public string? Description { get; set; }
        public Guid? GlTypeProfileId { get; set; }
    }

}
