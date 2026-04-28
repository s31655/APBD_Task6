namespace APBD_TASK6.DTOs
{
    public class AppointmentDetailsDto
    {
        public int IdAppointment { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public int IdPatient { get; set; }
        public int IdDoctor { get; set; }
        public string PatientFullName { get; set; } = string.Empty;
        public string PatientEmail { get; set; } = string.Empty;
        public string DoctorFullName { get; set; } = string.Empty;
    }
}
