using System;
using System.Data;
using System.Linq;
using EduVance.BusinessLogic.Repository;
using EduVance.Models;

namespace EduVance.BusinessLogic.Controller
{
    public sealed class StudentController
    {
        private readonly StudentRepository repository;

        public StudentController(string connectionString)
        {
            repository = new StudentRepository(connectionString);
        }

        public DataTable SearchStudents(string nameFilter, string idFilter, bool showInactive = false)
        {
            return repository.Search((nameFilter ?? "").Trim(), (idFilter ?? "").Trim(), showInactive);
        }

        public int SaveStudent(StudentRecord student)
        {
            if (student == null) throw new ArgumentNullException("student");
            student.FirstName = Trim(student.FirstName);
            student.MiddleName = Trim(student.MiddleName);
            student.LastName = Trim(student.LastName);
            student.FullName = String.Join(" ", new[] {
                student.FirstName, student.MiddleName, student.LastName
            }.Where(part => part.Length > 0).ToArray());
            student.Gender = Trim(student.Gender);
            student.StreetAddress = Trim(student.StreetAddress);
            student.Barangay = Trim(student.Barangay);
            student.CityMunicipality = Trim(student.CityMunicipality);
            student.Province = Trim(student.Province);
            student.PostalCode = Trim(student.PostalCode);
            student.Address = BuildAddress(student);
            student.ContactNumber = Trim(student.ContactNumber);
            student.EmailAddress = Trim(student.EmailAddress);
            student.GuardianName = Trim(student.GuardianName);
            student.GuardianRelationship = Trim(student.GuardianRelationship);
            student.GuardianContactNumber = Trim(student.GuardianContactNumber);

            if (student.StudentID < 0)
                throw new ArgumentException("Invalid student ID.");
            if (student.FirstName.Length == 0 || student.LastName.Length == 0)
                throw new ArgumentException("Please enter the student's first and last names.");
            if (student.FullName.Length > 150)
                throw new ArgumentException("Full name exceeds 150 characters.");
            if (student.Gender.Length == 0)
                throw new ArgumentException("Please select a gender.");
            if (student.DateOfBirth.Date > DateTime.Today)
                throw new ArgumentException("Date of birth cannot be in the future.");
            if (student.StreetAddress.Length == 0 || student.Barangay.Length == 0 ||
                student.CityMunicipality.Length == 0 || student.Province.Length == 0)
                throw new ArgumentException("Please complete the address fields.");
            if (student.Address.Length > 300)
                throw new ArgumentException("Combined address exceeds 300 characters.");
            if (student.ContactNumber.Length == 0 || student.EmailAddress.Length == 0)
                throw new ArgumentException("Please complete the student's contact and email address.");
            if (student.GuardianName.Length == 0 || student.GuardianRelationship.Length == 0 ||
                student.GuardianContactNumber.Length == 0)
                throw new ArgumentException("Please complete the guardian information.");

            return repository.Save(student);
        }

        private static string Trim(string value)
        {
            return (value ?? "").Trim();
        }

        private static string BuildAddress(StudentRecord s)
        {
            System.Collections.Generic.List<string> parts =
                new System.Collections.Generic.List<string>();
            if (s.StreetAddress.Length > 0) parts.Add(s.StreetAddress);
            if (s.Barangay.Length > 0) parts.Add(s.Barangay);
            if (s.CityMunicipality.Length > 0) parts.Add(s.CityMunicipality);
            if (s.Province.Length > 0) parts.Add(s.Province);
            if (s.PostalCode.Length > 0) parts.Add(s.PostalCode);
            return String.Join(", ", parts.ToArray());
        }


        public bool HasLinkedRecords(int studentId)
        {
            if (studentId <= 0) throw new ArgumentException("Select a student first.");
            return repository.HasLinkedRecords(studentId);
        }

        public int DeactivateStudent(int studentId, string status, string reason, string actor)
        {
            if (studentId <= 0) throw new ArgumentException("Select a student first.");
            string[] allowed = { "Dropped Out", "Stopped Attending", "Transferred", "Other" };
            if (Array.IndexOf(allowed, status) < 0)
                throw new ArgumentException("Select a valid deactivation reason.");
            reason = Trim(reason);
            if (reason.Length > 300)
                throw new ArgumentException("The explanation must be 300 characters or fewer.");
            return repository.Deactivate(studentId, status, reason, Trim(actor));
        }

        public int ReactivateStudent(int studentId, string actor)
        {
            if (studentId <= 0) throw new ArgumentException("Select a student first.");
            return repository.Reactivate(studentId, Trim(actor));
        }

        public int DeleteStudent(int studentId)
        {
            if (studentId <= 0) throw new ArgumentException("Select a student first.");
            return repository.Delete(studentId);
        }
    }
}
