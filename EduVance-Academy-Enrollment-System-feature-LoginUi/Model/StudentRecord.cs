using System;

namespace EduVance.Models
{
    public sealed class StudentRecord
    {
        public int StudentID { get; set; }
        public string FullName { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string Gender { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Address { get; set; }
        public string StreetAddress { get; set; }
        public string Barangay { get; set; }
        public string CityMunicipality { get; set; }
        public string Province { get; set; }
        public string PostalCode { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        public string GuardianName { get; set; }
        public string GuardianRelationship { get; set; }
        public string GuardianContactNumber { get; set; }
    }
}
