using System;

namespace Complaint_management_system.Models
{
    public class Complaint
    {
        public int ComplaintID { get; set; }
        public string TrackingNo { get; set; }
        public string HighwayNo { get; set; }
        public string Category { get; set; }
        public string Location { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public DateTime SubmittedAt { get; set; }

        // NEW FIELDS
        public int? AssignedOfficerID { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string AssignedOfficerName { get; set; } // Used just to display the name on the Admin screen

        // IMAGE UPLOA
        public string? ImagePath { get; set; }
        public string? Remarks { get; set; } // Officer's resolution notes
    }
}