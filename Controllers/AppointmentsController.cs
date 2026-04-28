using APBD_TASK6.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace APBD_TASK6.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AppointmentsController : ControllerBase
    {
        private readonly string _connectionString;

        public AppointmentsController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing 'DefaultConnection' in appsettings.json.");
        }

        [HttpGet]
        public IActionResult GetAppointments()
        {
            try
            {
                var appointments = new List<AppointmentListDto>();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using var command = new SqlCommand(
                        @"SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, p.FirstName + ' ' + p.LastName AS PatientFullName, p.Email AS PatientEmail
                        FROM dbo.Appointments a
                        JOIN dbo.Patients p ON a.IdPatient = p.IdPatient;", connection);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            appointments.Add(new AppointmentListDto
                            {
                                IdAppointment = reader.GetInt32(0),
                                AppointmentDate = reader.GetDateTime(1),
                                Status = reader.GetString(2),
                                Reason = reader.GetString(3),
                                PatientFullName = reader.GetString(4),
                                PatientEmail = reader.GetString(5)
                            });
                        }
                    }
                }

                return Ok(appointments);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ErrorResponseDto { Message = ex.Message });
            }
        }
        [HttpGet("{AppointmentId:int}")]
        public IActionResult GetAppointment(int AppointmentId)
        {
            try
            {
                AppointmentDetailsDto? appointment = null;

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using var command = new SqlCommand(@"SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason, a.IdPatient, p.FirstName + ' ' + p.LastName AS PatientFullName,
                                                       p.Email AS PatientEmail, a.IdDoctor, d.FirstName + ' ' + d.LastName AS DoctorFullName
                                                       FROM dbo.Appointments a
                                                       JOIN dbo.Patients p ON a.IdPatient = p.IdPatient
                                                       JOIN dbo.Doctors d ON a.IdDoctor = d.IdDoctor
                                                       WHERE a.IdAppointment = @IdAppointment;", connection);

                    command.Parameters.Add(new SqlParameter("@IdAppointment", System.Data.SqlDbType.Int)
                    {
                        Value = AppointmentId
                    });

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            appointment = new AppointmentDetailsDto
                            {
                                IdAppointment = reader.GetInt32(0),
                                AppointmentDate = reader.GetDateTime(1),
                                Status = reader.GetString(2),
                                Reason = reader.GetString(3),
                                IdPatient = reader.GetInt32(4),
                                PatientFullName = reader.GetString(5),
                                PatientEmail = reader.GetString(6),
                                IdDoctor = reader.GetInt32(7),
                                DoctorFullName = reader.GetString(8),
                            };
                        }
                    }
                }

                if (appointment == null)
                    return NotFound(new ErrorResponseDto { Message = $"Appointment with ID {AppointmentId} not found." });

                return Ok(appointment);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ErrorResponseDto { Message = ex.Message });
            }
        }
        [HttpPost]
        public IActionResult CreateAppointment([FromBody] CreateAppointmentRequestDto dto)
        {
            try
            {
                int newId;
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using var command = new SqlCommand(
                        @"INSERT INTO dbo.Appointments (IdPatient, IdDoctor, AppointmentDate, Status, Reason)
                        VALUES (@IdPatient, @IdDoctor, @AppointmentDate, @Status, @Reason);
                        SELECT SCOPE_IDENTITY();", connection);
                    command.Parameters.AddWithValue("@IdPatient", dto.IdPatient);
                    command.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
                    command.Parameters.AddWithValue("@AppointmentDate", dto.AppointmentDate);
                    command.Parameters.AddWithValue("@Status", dto.Status);
                    command.Parameters.AddWithValue("@Reason", dto.Reason);
                    newId = Convert.ToInt32(command.ExecuteScalar());
                }
                return CreatedAtAction(nameof(GetAppointment), new { AppointmentId = newId }, null);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ErrorResponseDto { Message = ex.Message });
            }
        }
        [HttpPut("{AppointmentId:int}")]
        public IActionResult UpdateAppointment(int AppointmentId, [FromBody] UpdateAppointmentRequestDto dto)
        {
            if (AppointmentId <= 0)
            {
                return BadRequest(new ErrorResponseDto { Message = "Invalid appointment ID." });
            }
            if (dto == null)
            {
                return BadRequest(new ErrorResponseDto { Message = "Request body cannot be null." });
            }
            if (dto.IdPatient <= 0)
            {
                return BadRequest(new ErrorResponseDto { Message = "Id of the Patient can not be less or equal to 0." });
            }
            if (dto.IdDoctor <= 0)
            {
                return BadRequest(new ErrorResponseDto { Message = "Id of the Doctor can not be less or equal to 0." });
            }
            if (!string.IsNullOrWhiteSpace(dto.Reason))
            {
                return BadRequest(new ErrorResponseDto { Message = "Status can not be empty." });
            }
            if (dto.Reason.Length > 500)
            {
                return BadRequest(new ErrorResponseDto { Message = "Reason can not exceed 500 characters." });
            }
            try
            {
                int rowsAffected;
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using var command = new SqlCommand(
                        @"UPDATE dbo.Appointments
                        SET IdPatient = @IdPatient, IdDoctor = @IdDoctor, AppointmentDate = @AppointmentDate, Status = @Status, Reason = @Reason
                        WHERE IdAppointment = @IdAppointment;", connection);
                    command.Parameters.AddWithValue("@IdPatient", dto.IdPatient);
                    command.Parameters.AddWithValue("@IdDoctor", dto.IdDoctor);
                    command.Parameters.AddWithValue("@AppointmentDate", dto.AppointmentDate);
                    command.Parameters.AddWithValue("@Status", dto.Status);
                    command.Parameters.AddWithValue("@Reason", dto.Reason);
                    command.Parameters.AddWithValue("@IdAppointment", AppointmentId);
                    rowsAffected = command.ExecuteNonQuery();
                }
                if (rowsAffected == 0)
                {
                    return NotFound(new ErrorResponseDto { Message = $"Appointment with ID {AppointmentId} not found." });
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ErrorResponseDto { Message = ex.Message });
            }
        }
        [HttpDelete("{AppointmentId:int}")]
        public IActionResult DeleteAppointment(int AppointmentId)
        {
            if (AppointmentId <= 0)
            {
                return BadRequest(new ErrorResponseDto { Message = "Invalid appointment ID." });
            }
            try
            {
                int rowsAffected;
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using var command = new SqlCommand(
                        @"DELETE FROM dbo.Appointments WHERE IdAppointment = @IdAppointment;", connection);
                    command.Parameters.AddWithValue("@IdAppointment", AppointmentId);
                    rowsAffected = command.ExecuteNonQuery();
                }
                if (rowsAffected == 0)
                {
                    return NotFound(new ErrorResponseDto { Message = $"Appointment with ID {AppointmentId} not found." });
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ErrorResponseDto { Message = ex.Message });
            }
        }
    }
}