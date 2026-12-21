using AkerpSuite.Server.Constants;
using AkerpSuite.Server.Dtos.Auth;
using AkerpSuite.Server.DTOs.Role;
using AkerpSuite.Server.Helpers;
using AkerpSuite.Server.Services;
using DocumentFormat.OpenXml.Bibliography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Net.NetworkInformation;
using System.Security.Claims;
using System.Text.Json;

namespace AkerpSuite.Server.Controllers
{
    [Route("api/admin")]
    [ApiController]
    [Authorize]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _service;

        public AdminController(IAdminService service)
        {
            _service = service;
        }

        #region Dashboard – Role-based Summary

        [HttpGet("dashboard")]
        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            // JWT token se RoleId nikalo
            var roleIdClaim = User.FindFirst("RoleId")?.Value;

            if (string.IsNullOrEmpty(roleIdClaim))
                return Unauthorized(new { Success = false, Message = "Invalid token — RoleId missing" });

            int roleId = int.Parse(roleIdClaim);

            var data = await _service.GetDashboardAsync(roleId);

            return Ok(new { Success = true, Data = data });
        }
        // Controller
        [HttpGet("dashboard/detail/{cardKey}")]
        [Authorize]
        public async Task<IActionResult> GetDashboardDetail(string cardKey)
        {
            var data = await _service.GetDashboardDetailAsync(cardKey);
            return Ok(new { Success = true, Data = data });
        }
        #endregion

        #region Role Management (CRUD)

        [HttpPost("creteroles")]
        [RequirePermission("Role", "Create")]
        public async Task<IActionResult> CreateRole([FromBody] RoleRequestDto request)
        {
            var data = await _service.CreateRoleAsync(request);
            return Ok(new { Success = true, Message = "Role created successfully", Data = data });
        }

        [HttpGet("getallroles")]
        [RequirePermission("Role", "View")]
        public async Task<IActionResult> GetRoles()
        {
            var data = await _service.GetRolesAsync();
            return Ok(new { Success = true, Data = data });
        }

        [HttpGet("getrolesbyid/{id}")]
        [RequirePermission("Role", "View")]
        public async Task<IActionResult> GetRole(int id)
        {
            var data = await _service.GetRoleByIdAsync(id);
            if (data == null)
                return NotFound(new { Success = false, Message = "Role not found" });
            return Ok(new { Success = true, Data = data });
        }

        [HttpPut("updateroles/{id}")]
        [RequirePermission("Role", "Update")]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] RoleRequestDto request)
        {
            var updated = await _service.UpdateRoleAsync(id, request);
            if (!updated)
                return NotFound(new { Success = false, Message = "Role not found" });
            return Ok(new { Success = true, Message = "Role updated successfully" });
        }

        [HttpDelete("deleteroles/{id}")]
        [RequirePermission("Role", "Delete")]
        public async Task<IActionResult> DeleteRole(int id)
        {
            var deleted = await _service.DeleteRoleAsync(id);
            if (!deleted)
                return NotFound(new { Success = false, Message = "Role not found" });
            return Ok(new { Success = true, Message = "Role deleted successfully" });
        }

        #endregion

        #region Role–Permission Mapping (CRUD + Assign/Remove)

        [HttpPost("createpermissions")]
        [RequirePermission("Permission", "Create")]
        public async Task<IActionResult> CreatePermission([FromBody] PermissionRequestDto request)
        {
            var data = await _service.CreatePermissionAsync(request);
            return Ok(new { Success = true, Message = "Permission created successfully", Data = data });
        }

        [HttpGet("getallpermissions")]
        [RequirePermission("Permission", "View")]
        public async Task<IActionResult> GetPermissions()
        {
            var data = await _service.GetPermissionsAsync();
            return Ok(new { Success = true, Data = data });
        }

        [HttpGet("getpermissions/{id}")]
        [RequirePermission("Permission", "View")]
        public async Task<IActionResult> GetPermission(int id)
        {
            var data = await _service.GetPermissionByIdAsync(id);
            if (data == null)
                return NotFound(new { Success = false, Message = "Permission not found" });
            return Ok(new { Success = true, Data = data });
        }

        [HttpPut("updatepermissions/{id}")]
        [RequirePermission("Permission", "Update")]
        public async Task<IActionResult> UpdatePermission(int id, [FromBody] PermissionRequestDto request)
        {
            var updated = await _service.UpdatePermissionAsync(id, request);
            if (!updated)
                return NotFound(new { Success = false, Message = "Permission not found" });
            return Ok(new { Success = true, Message = "Permission updated successfully" });
        }

        [HttpDelete("deletepermissions/{id}")]
        [RequirePermission("Permission", "Delete")]
        public async Task<IActionResult> DeletePermission(int id)
        {
            var deleted = await _service.DeletePermissionAsync(id);
            if (!deleted)
                return NotFound(new { Success = false, Message = "Permission not found" });
            return Ok(new { Success = true, Message = "Permission deleted successfully" });
        }

        [HttpPatch("permissions/{id}/toggle-status")]
        [RequirePermission("Permission", "Manage")]
        public async Task<IActionResult> TogglePermissionStatus(int id)
        {
            var updated = await _service.ToggleStatusAsync(id);
            if (!updated)
                return NotFound(new { Success = false, Message = "Permission not found" });
            return Ok(new { Success = true, Message = "Permission status updated successfully" });
        }

        // Role Permission Mapping

        [HttpPost("assignpermissions")]
        [RequirePermission("Permission", "Manage")]
        public async Task<IActionResult> AssignPermissions([FromBody] RolePermissionRequestDto request)
        {
            var result = await _service.AssignPermissionsAsync(request);
            return Ok(new { Success = result, Message = "Permissions assigned successfully" });
        }

        [HttpGet("getrolepermissions/{roleId}")]
        [RequirePermission("Permission", "View")]
        public async Task<IActionResult> GetRolePermissions(int roleId)
        {
            var data = await _service.GetRolePermissionsAsync(roleId);
            return Ok(new { Success = true, Data = data });
        }

        [HttpDelete("removerolepermission/{roleId}/{permissionId}")]
        [RequirePermission("Permission", "Manage")]
        public async Task<IActionResult> RemovePermission(int roleId, int permissionId)
        {
            var result = await _service.RemovePermissionAsync(roleId, permissionId);
            if (!result)
                return NotFound(new { Success = false, Message = "Permission mapping not found" });
            return Ok(new { Success = result, Message = "Permission removed successfully" });
        }

        #endregion

        #region Employee Management (CRUD + Status Toggle)

        [HttpPost("CreateEmployee")]
        [RequirePermission("Employee", "Create")]
        public async Task<IActionResult> CreateEmployee([FromBody] EmployeeRequestDto request)
        {
            var creatorRole = User.FindFirst(ClaimTypes.Role)?.Value
                ?? throw new UnauthorizedAccessException("Role not found in token.");

            var data = await _service.CreateEmployeeAsync(request, creatorRole);
            return Ok(new { Success = true, Message = "Employee created successfully", Data = data });
        }

        [HttpGet("getallemployees")]
        [RequirePermission("Employee", "View")]
        public async Task<IActionResult> GetAllEmployees(
                    [FromQuery] int? departmentId,
                    [FromQuery] int? roleId,
                    [FromQuery] string? status,
                    [FromQuery] int? designationId)
        {
            var viewerRole = User.FindFirst(ClaimTypes.Role)?.Value
                ?? throw new UnauthorizedAccessException("Role not found in token.");

            var data = await _service.GetAllEmployeesAsync(departmentId, roleId, status, designationId, viewerRole);
            return Ok(new { Success = true, Data = data });
        }

        [HttpGet("getemployee/{id}")]
        [RequirePermission("Employee", "View")]
        public async Task<IActionResult> GetEmployee(int id)
        {
            var data = await _service.GetEmployeeByIdAsync(id);
            if (data == null)
                return NotFound(new { Success = false, Message = "Employee not found" });
            return Ok(new { Success = true, Data = data });
        }

        [HttpPut("updateemployee/{id}")]
        [RequirePermission("Employee", "Update")]
        public async Task<IActionResult> UpdateEmployee(int id, [FromBody] EmployeeRequestDto request)
        {
            var existingEmployee = await _service.GetEmployeeByIdAsync(id);
            if (existingEmployee == null)
                return NotFound(new { Success = false, Message = "Employee not found" });

            var updated = await _service.UpdateEmployeeAsync(id, request, existingEmployee.PhotoPath ?? string.Empty);
            if (!updated)
                return NotFound(new { Success = false, Message = "Employee could not be updated" });

            return Ok(new { Success = true, Message = "Employee updated successfully" });
        }

        [HttpDelete("deleteemployee/{id}")]
        [RequirePermission("Employee", "Delete")]
        public async Task<IActionResult> DeleteEmployee(int id)
        {
            var deleted = await _service.DeleteEmployeeAsync(id);
            if (!deleted)
                return NotFound(new { Success = false, Message = "Employee not found" });
            return Ok(new { Success = true, Message = "Employee deleted successfully" });
        }

        [HttpPatch("employees/{id}/toggle-status")]
        [RequirePermission("Employee", "Update")]
        public async Task<IActionResult> ToggleEmployeeStatus(int id, [FromBody] EmployeeRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.EmploymentStatus))
                return BadRequest(new { Success = false, Message = "Employment status is required" });

            var updated = await _service.ToggleEmployeeStatusAsync(id, request.EmploymentStatus);
            if (!updated)
                return NotFound(new { Success = false, Message = "Employee not found" });

            return Ok(new { Success = true, Message = $"Employee status changed to {request.EmploymentStatus}" });
        }

        #endregion

        #region Department Management (CRUD)

        // POST /api/department
        [HttpPost("CreateDepartment")]
        [RequirePermission("Department", "Create")]
        public async Task<IActionResult> CreateDepartment([FromBody] DepartmentRequestDto request)
        {
            var data = await _service.CreateDepartmentAsync(request);
            return Ok(new { Success = true, Message = "Department created successfully", Data = data });
        }

        // GET /api/department
        [HttpGet("GetDepartments")]
        [RequirePermission("Department", "View")]
        public async Task<IActionResult> GetDepartments()
        {
            var data = await _service.GetDepartmentsAsync();
            return Ok(new { Success = true, Data = data });
        }

        // GET /api/department/{id}
        [HttpGet("GetDepartmentById/{id}")]
        [RequirePermission("Department", "View")]
        public async Task<IActionResult> GetDepartment(int id)
        {
            var data = await _service.GetDepartmentByIdAsync(id);

            if (data == null)
                return NotFound(new { Success = false, Message = "Department not found" });

            return Ok(new { Success = true, Data = data });
        }

        // PUT /api/department/{id}
        [HttpPut("UpdateDepartment/{id}")]
        [RequirePermission("Department", "Update")]
        public async Task<IActionResult> UpdateDepartment(int id, [FromBody] DepartmentRequestDto request)
        {
            var updated = await _service.UpdateDepartmentAsync(id, request);

            if (!updated)
                return NotFound(new { Success = false, Message = "Department not found" });

            return Ok(new { Success = true, Message = "Department updated successfully" });
        }

        // DELETE /api/department/{id}
        [HttpDelete("DeleteDepartment/{id}")]
        [RequirePermission("Department", "Delete")]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            var deleted = await _service.DeleteDepartmentAsync(id);

            if (!deleted)
                return NotFound(new { Success = false, Message = "Department not found" });

            return Ok(new { Success = true, Message = "Department deleted successfully" });
        }

        #endregion

        #region Designation Management (CRUD)

        // POST /api/admin/CreateDesignation
        [HttpPost("CreateDesignation")]
        [RequirePermission("Designation", "Create")]
        public async Task<IActionResult> CreateDesignation([FromBody] DesignationRequestDto request)
        {
            var data = await _service.CreateDesignationAsync(request);
            return Ok(new { Success = true, Message = "Designation created successfully", Data = data });
        }

        // GET /api/admin/GetDesignations
        [HttpGet("GetDesignations")]
        [RequirePermission("Designation", "View")]
        public async Task<IActionResult> GetDesignations()
        {
            var data = await _service.GetDesignationsAsync();
            return Ok(new { Success = true, Data = data });
        }

        // GET /api/admin/GetDesignationById/1
        [HttpGet("GetDesignationById/{id}")]
        [RequirePermission("Designation", "View")]
        public async Task<IActionResult> GetDesignationById(int id)
        {
            var data = await _service.GetDesignationByIdAsync(id);

            if (data == null)
                return NotFound(new { Success = false, Message = "Designation not found" });

            return Ok(new { Success = true, Data = data });
        }

        // PUT /api/admin/UpdateDesignation/1
        [HttpPut("UpdateDesignation/{id}")]
        [RequirePermission("Designation", "Update")]
        public async Task<IActionResult> UpdateDesignation(int id, [FromBody] DesignationRequestDto request)
        {
            var updated = await _service.UpdateDesignationAsync(id, request);

            if (!updated)
                return NotFound(new { Success = false, Message = "Designation not found" });

            return Ok(new { Success = true, Message = "Designation updated successfully" });
        }

        // DELETE /api/admin/DeleteDesignation/1
        [HttpDelete("DeleteDesignation/{id}")]
        [RequirePermission("Designation", "Delete")]
        public async Task<IActionResult> DeleteDesignation(int id)
        {
            var deleted = await _service.DeleteDesignationAsync(id);

            if (!deleted)
                return NotFound(new { Success = false, Message = "Designation not found" });

            return Ok(new { Success = true, Message = "Designation deleted successfully" });
        }

        #endregion

        #region Page Master & Role-Page Access Mapping

        // POST: api/admin/addpage
        [HttpPost("addpage")]
        [RequirePermission("PageMaster", "Create")]
        public async Task<IActionResult> AddPage([FromBody] PageMasterRequestDto request)
        {
            var result = await _service.AddPageAsync(request);
            if (!result)
                return BadRequest(new { Success = false, Message = "Failed to add page" });

            return Ok(new { Success = true, Message = "Page added successfully" });
        }
        // GET: api/admin/getallpages
        [HttpGet("getallpages")]
        [RequirePermission("PageMaster", "View")]
        public async Task<IActionResult> GetAllPages()
        {
            var data = await _service.GetAllPagesAsync();
            return Ok(new { Success = true, Data = data });
        }

        // GET: api/admin/getrolepages/3
        [HttpGet("getrolepages/{roleId}")]
        [RequirePermission("PageMaster", "View")]
        public async Task<IActionResult> GetRolePages(int roleId)
        {
            var data = await _service.GetPagesByRoleAsync(roleId);
            return Ok(new { Success = true, Data = data });
        }

        // PUT: api/admin/updaterolepages
        [HttpPut("updaterolepages")]
        [RequirePermission("PageMaster", "Update")]
        public async Task<IActionResult> UpdateRolePages([FromBody] RolePageUpdateRequestDto request)
        {
            var result = await _service.UpdateRolePagesAsync(request);
            if (!result)
                return BadRequest(new { Success = false, Message = "Failed to update pages" });

            return Ok(new { Success = true, Message = "Pages updated successfully" });
        }
        // PUT: api/admin/updatepage
        [HttpPut("updatepage")]
        [RequirePermission("PageMaster", "Update")]
        public async Task<IActionResult> UpdatePage([FromBody] PageMasterUpdateRequestDto request)
        {
            var result = await _service.UpdatePageAsync(request);
            if (!result)
                return BadRequest(new { Success = false, Message = "Failed to update page" });

            return Ok(new { Success = true, Message = "Page updated successfully" });
        }
        // DELETE: api/admin/deletepage/3
        [HttpDelete("deletepage/{pageId}")]
        [RequirePermission("PageMaster", "Delete")]
        public async Task<IActionResult> DeletePage(int pageId)
        {
            var result = await _service.DeletePageAsync(pageId);
            if (!result)
                return BadRequest(new { Success = false, Message = "Failed to delete page" });

            return Ok(new { Success = true, Message = "Page deleted successfully" });
        }
        #endregion

        #region Attendance dashbord,Marking, History, Regularization & Summary 

        [HttpPost("mark")]
        [RequirePermission("Attendance", "Manage")]
        public async Task<IActionResult> MarkAttendance([FromBody] AttendanceRequestDto request)
        {
            if (User.IsInRole(Roles.Employee))
            {
                request.EmpId = User.GetEmpId();
            }
            var result = await _service.MarkAttendanceAsync(request);
            var isLate = result.LateMinutes > 0;
            var message = isLate
                ? $"Attendance marked as Late by {result.LateMinutes} minute(s). " +
                $"Sent for HR approval." : "Attendance marked successfully";

            return Ok(new
            {
                Success = true,
                Message = message,
                AttId = result.AttId,
                IsLate = isLate,
                LateMinutes = result.LateMinutes
            });
        }

        // PUT /api/attendance/{attId}/edit
        [HttpPut("{attId}/edit")]
        [RequirePermission("Attendance", "Manage")]
        public async Task<IActionResult> EditAttendance(int attId, [FromBody] AttendanceRequestDto request)
        {
            var empIdClaim = User.FindFirst("emp_id")?.Value;
            int.TryParse(empIdClaim, out int editedBy);
            request.CreatedBy = editedBy; // reuse field as "EditedBy" tracking

            var result = await _service.EditAttendanceAsync(attId, request);
            if (!result)
                return NotFound(new { Success = false, Message = "Attendance record not found" });

            return Ok(new { Success = true, Message = "Attendance updated successfully" });
        }

        // GET /api/attendance/employee/{empId}?fromDate=&toDate=
        [HttpGet("employee/{empId}")]
        [RequirePermission("Attendance", "View")]
        public async Task<IActionResult> GetByEmployee(
            int empId,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var data = await _service.GetAttendanceByEmpAsync(empId, fromDate, toDate);
            return Ok(new { Success = true, Data = data });
        }

        // GET /api/attendance/all?empId=&attDate=&status=&fromDate=&toDate=
        [HttpGet("all")]
        [RequirePermission("Attendance", "View")]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? empId,
            [FromQuery] DateTime? attDate,
            [FromQuery] string? status,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var data = await _service.GetAllAttendanceAsync(empId, attDate, status, fromDate, toDate);
            return Ok(new { Success = true, Data = data });
        }

        // POST /api/attendance/regularization
        [HttpPost("regularization")]
        public async Task<IActionResult> CreateRegRequest([FromBody] AttendanceRegRequestDto request)
        {
            var requestId = await _service.CreateRegRequestAsync(request);
            return Ok(new { Success = true, Message = "Regularization request submitted", RequestId = requestId });
        }

        // GET /api/attendance/regularization?empId=&status=
        [HttpGet("regularization")]
        [RequirePermission("Attendance", "View")]
        public async Task<IActionResult> GetRegRequests(
            [FromQuery] int? empId,
            [FromQuery] string? status,
            [FromQuery] string? requestType)
        {
            var data = await _service.GetAllRegRequestsAsync(empId, status, requestType);
            return Ok(new { Success = true, Data = data });
        }

        // PATCH /api/attendance/regularization/{requestId}/action?status=Approved&approvedBy=5
        [HttpPatch("regularization/{requestId}/action")]
        [RequirePermission("Attendance", "Approve")]
        public async Task<IActionResult> RegAction(int requestId, [FromQuery] string status, [FromQuery] int approvedBy)
        {
            var result = await _service.RegActionAsync(requestId, status, approvedBy);
            return Ok(new { Success = result, Message = $"Request {status} successfully" });
        }

        // POST /api/attendance/summary/generate
        [HttpPost("summary/generate")]
        [RequirePermission("Attendance", "Manage")]
        public async Task<IActionResult> GenerateSummary([FromBody] AttendanceSummaryRequestDto request)
        {
            var summaryId = await _service.GenerateSummaryAsync(request.EmpId, request.Month, request.Year);
            return Ok(new { Success = true, Message = "Summary generated successfully", SummaryId = summaryId });
        }

        // GET /api/attendance/summary?empId=&month=&year=
        [HttpGet("summary")]
        [RequirePermission("Attendance", "View")]
        public async Task<IActionResult> GetSummary(
            [FromQuery] int? empId,
            [FromQuery] int? month,
            [FromQuery] int? year)
        {
            var data = await _service.GetSummaryAsync(empId, month, year);
            return Ok(new { Success = true, Data = data });
        }

        [HttpGet("dashboard-stats")]
        [RequirePermission("Attendance", "View")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var data = await _service.GetAttendanceDashboardStatsAsync();
            return Ok(new { Success = true, Data = data });
        }

        [HttpGet("sunday-holiday-status")]
        [RequirePermission("Attendance", "View")]
        public async Task<IActionResult> GetSundayHolidayStatus([FromQuery] int month, [FromQuery] int year)
        {
            var data = await _service.GetSundayHolidayStatusAsync(month, year);
            return Ok(new { Success = true, Data = data });
        }

        [HttpGet("sunday-holiday-status/pdf")]
        [RequirePermission("Attendance", "Report")]
        public async Task<IActionResult> DownloadSundayHolidayStatusPdf([FromQuery] int month, [FromQuery] int year)
        {
            var bytes = await _service.GetSundayHolidayStatusPdfAsync(month, year);
            var fileName = $"Sunday_Holiday_Working_Status_{month:D2}_{year}.pdf";
            return File(bytes, "application/pdf", fileName);
        }

        [HttpPost("sunday-holiday-status/mark")]
        [RequirePermission("Attendance", "Manage")]
        public async Task<IActionResult> MarkSundayDuty([FromBody] SundayDutyRequestDto request)
        {
            var empIdClaim = User.FindFirst("emp_id")?.Value;
            int.TryParse(empIdClaim, out int createdBy);

            await _service.MarkSundayDutyAsync(request, createdBy);
            return Ok(new { Success = true, Message = "Sunday/Holiday duty status saved" });
        }

        [HttpGet("attendancereport/monthly")]
        [RequirePermission("Report", "View")]
        public async Task<IActionResult> GetMonthlyAttendanceReport([FromQuery] int month, [FromQuery] int year, [FromQuery] int? empId)
        {
            var data = await _service.GetMonthlyAttendanceReportAsync(month, year, empId);
            return Ok(new { Success = true, Data = data });
        }

        #endregion

        #region Leave – Types, Balance & Requests

        // POST api/leave/types
        [HttpPost("types")]
        [RequirePermission("Leave", "Create")]
        public async Task<IActionResult> CreateLeaveType([FromBody] LeaveTypeRequestDto request)
        {
            var data = await _service.CreateLeaveTypeAsync(request);
            return Ok(new { Success = true, Message = "Leave type created successfully", Data = data });
        }

        // GET api/leave/types
        [HttpGet("types")]
        [RequirePermission("Leave", "View")]
        public async Task<IActionResult> GetAllLeaveTypes()
        {
            var data = await _service.GetAllLeaveTypesAsync();
            return Ok(new { Success = true, Data = data });
        }

        // GET api/leave/types/1
        [HttpGet("types/{id}")]
        [RequirePermission("Leave", "View")]
        public async Task<IActionResult> GetLeaveTypeById(int id)
        {
            var data = await _service.GetLeaveTypeByIdAsync(id);
            if (data == null)
                return NotFound(new { Success = false, Message = "Leave type not found" });
            return Ok(new { Success = true, Data = data });
        }

        // PUT api/leave/types/1
        [HttpPut("types/{id}")]
        [RequirePermission("Leave", "Update")]
        public async Task<IActionResult> UpdateLeaveType(int id, [FromBody] LeaveTypeRequestDto request)
        {
            var updated = await _service.UpdateLeaveTypeAsync(id, request);
            if (!updated)
                return NotFound(new { Success = false, Message = "Leave type not found" });
            return Ok(new { Success = true, Message = "Leave type updated successfully" });
        }

        // DELETE api/leave/types/1
        [HttpDelete("types/{id}")]
        [RequirePermission("Leave", "Delete")]
        public async Task<IActionResult> DeleteLeaveType(int id)
        {
            var deleted = await _service.DeleteLeaveTypeAsync(id);
            if (!deleted)
                return NotFound(new { Success = false, Message = "Leave type not found" });
            return Ok(new { Success = true, Message = "Leave type deleted successfully" });
        }

        // GET api/leave/allocation/5?year=2026
        [HttpGet("allocation/{employeeId}")]
        [RequirePermission("LeaveBalance", "View")]
        public async Task<IActionResult> GetLeaveAllocation(int employeeId, [FromQuery] int? year)
        {
            var data = await _service.GetLeaveAllocationByEmployeeAsync(employeeId, year ?? DateTime.Now.Year);
            return Ok(new { Success = true, Data = data });
        }

        // POST api/leave/allocation
        [HttpPost("allocation")]
        [RequirePermission("LeaveBalance", "Update")]
        public async Task<IActionResult> SaveLeaveAllocation([FromBody] SaveLeaveAllocationRequestDto request)
        {
            try
            {
                var data = await _service.SaveLeaveAllocationAsync(request);
                return Ok(new { Success = true, Message = "Leave allocation saved successfully", Data = data });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Success = false, Message = ex.Message });
            }
            catch (MySqlConnector.MySqlException ex) when (ex.SqlState == "45000")
            {
                // SP ke SIGNAL wala message (total < used guard)
                return BadRequest(new { Success = false, Message = ex.Message });
            }
        }
        // Leave Balance

        // POST api/leave/balance/initialize
        [HttpPost("balance/initialize")]
        [RequirePermission("Leave", "Create")]
        public async Task<IActionResult> InitializeBalance([FromBody] LeaveBalanceInitRequestDto request)
        {
            var result = await _service.InitializeBalanceAsync(request.EmpId, request.Year);
            return Ok(new { Success = result, Message = "Leave balance initialized successfully" });
        }

        // GET api/leave/balance?empId=1&year=2025
        [HttpGet("balance")]
        public async Task<IActionResult> GetLeaveBalance([FromQuery] int empId, [FromQuery] int? year)
        {
            var currentYear = year ?? DateTime.Now.Year;
            var data = await _service.GetLeaveBalanceAsync(empId, currentYear);
            return Ok(new { Success = true, Data = data });
        }

        // GET api/leave/balance/all?year=2025
        [HttpGet("balance/all")]
        [RequirePermission("Leave", "View")]
        public async Task<IActionResult> GetAllLeaveBalances([FromQuery] int? year)
        {
            var currentYear = year ?? DateTime.Now.Year;
            var data = await _service.GetAllLeaveBalancesAsync(currentYear);
            return Ok(new { Success = true, Data = data });
        }
        // Leave Requests

        // POST api/leave/request
        [HttpPost("request")]
        public async Task<IActionResult> CreateLeaveRequest([FromBody] LeaveRequestDto request)
        {
            var data = await _service.CreateLeaveRequestAsync(request);
            return Ok(new { Success = true, Message = "Leave request submitted successfully", Data = data });
        }

        // GET api/leave/requests?empId=&status=&month=&year=
        [HttpGet("requests")]
        [RequirePermission("Leave", "View")]
        public async Task<IActionResult> GetAllLeaveRequests([FromQuery] int? empId, [FromQuery] string? status,
            [FromQuery] int? month, [FromQuery] int? year)
        {
            var data = await _service.GetAllLeaveRequestsAsync(empId, status, month, year);
            return Ok(new { Success = true, Data = data });
        }

        // GET api/leave/requests/5
        [HttpGet("requests/{leaveId}")]
        [RequirePermission("Leave", "View")]
        public async Task<IActionResult> GetLeaveRequestById(int leaveId)
        {
            var data = await _service.GetLeaveRequestByIdAsync(leaveId);
            if (data == null)
                return NotFound(new { Success = false, Message = "Leave request not found" });
            return Ok(new { Success = true, Data = data });
        }

        // PATCH api/leave/requests/5/action
        [HttpPatch("requests/{leaveId}/action")]
        [RequirePermission("Leave", "Approve")]
        public async Task<IActionResult> LeaveAction(int leaveId, [FromBody] LeaveActionRequestDto request)
        {
            // Auto-fill approvedBy from JWT token if not provided
            if (request.ApprovedBy <= 0)
            {
                var empIdClaim = User.FindFirst("emp_id")?.Value;
                if (int.TryParse(empIdClaim, out int empId))
                    request.ApprovedBy = empId;
            }

            var roleIdClaim = User.FindFirst("RoleId")?.Value;
            if (!int.TryParse(roleIdClaim, out int roleId))
                return Unauthorized(new { Success = false, Message = "Invalid token — RoleId missing" });

            try
            {
                var result = await _service.LeaveActionAsync(leaveId, request, roleId);
                if (!result)
                    return BadRequest(new { Success = false, Message = "No matching leave request found, or nothing changed." }); // CHANGED: clearer than generic text

                return Ok(new { Success = true, Message = $"Leave request {request.Status} successfully" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Success = false, Message = ex.Message });
            }
        }
        // PATCH api/admin/leave/short/{leaveId}/punch-times
        [HttpPatch("leave/short/{leaveId}/punch-times")]
        [RequirePermission("Leave", "Approve")]
        public async Task<IActionResult> HrEditShortLeavePunch(int leaveId, [FromBody] ShortLeaveHrEditDto request)
        {
            if (!User.TryGetEmpId(out int hrEmpId))
                return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

            await _service.HrEditShortLeavePunchAsync(leaveId, hrEmpId, request);
            return Ok(new { Success = true, Message = "Short leave punch times updated." });
        }

        // GET api/leave/history/{empId}?year=2025
        [HttpGet("history/{empId}")]
        [RequirePermission("Leave", "View")]
        public async Task<IActionResult> GetLeaveHistory(int empId, [FromQuery] int? year)
        {
            var data = await _service.GetLeaveHistoryAsync(empId, year);
            return Ok(new { Success = true, Data = data });
        }

        // Back Entry Detail

        // POST api/leave/balance
        [HttpPost("balance")]
        [RequirePermission("Leave", "Create")]
        public async Task<IActionResult> CreateLeaveBalance([FromBody] LeaveBalanceCreateRequestDto request)
        {
            try
            {
                var id = await _service.CreateLeaveBalanceAsync(request);
                return Ok(new { Success = true, Message = "Leave balance entry created successfully", Data = new { BalanceId = id } });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Success = false, Message = ex.Message });
            }
        }

        // GET api/leave/balance/5
        [HttpGet("balance/{balanceId}")]
        [RequirePermission("Leave", "View")]
        public async Task<IActionResult> GetLeaveBalanceById(int balanceId)
        {
            var data = await _service.GetLeaveBalanceByIdAsync(balanceId);
            if (data == null)
                return NotFound(new { Success = false, Message = "Leave balance entry not found" });
            return Ok(new { Success = true, Data = data });
        }

        // POST api/admin/leave/accrual/daily/run?date=2026-09-21
        [HttpPost("leave/accrual/daily/run")]
        [RequirePermission("Leave", "Manage")]
        public async Task<IActionResult> RunDailyLeaveAccrual([FromQuery] DateTime? date)
        {
            var processDate = date ?? DateTime.Today;
            await _service.ProcessDailyLeaveAccrualAsync(processDate);
            return Ok(new { Success = true, Message = $"Daily leave accrual processed for {processDate:yyyy-MM-dd}" });
        }

        // POST api/admin/leave/accrual/monthly-el/run?month=8&year=2026
        [HttpPost("leave/accrual/monthly-el/run")]
        [RequirePermission("Leave", "Manage")]
        public async Task<IActionResult> RunMonthlyELAccrual([FromQuery] int month, [FromQuery] int year)
        {
            await _service.ProcessMonthlyELAccrualAsync(month, year);
            return Ok(new { Success = true, Message = $"Monthly EL accrual processed for {month}/{year}" });
        }

        // PUT api/leave/balance/5
        [HttpPut("balance/{balanceId}")]
        [RequirePermission("Leave", "Update")]
        public async Task<IActionResult> UpdateLeaveBalance(int balanceId, [FromBody] LeaveBalanceUpdateRequestDto request)
        {
            var updated = await _service.UpdateLeaveBalanceAsync(balanceId, request);
            if (!updated)
                return NotFound(new { Success = false, Message = "Leave balance entry not found" });
            return Ok(new { Success = true, Message = "Leave balance updated successfully" });
        }

        // DELETE api/leave/balance/5
        [HttpDelete("balance/{balanceId}")]
        [RequirePermission("Leave", "Delete")]
        public async Task<IActionResult> DeleteLeaveBalance(int balanceId)
        {
            var deleted = await _service.DeleteLeaveBalanceAsync(balanceId);
            if (!deleted)
                return NotFound(new { Success = false, Message = "Leave balance entry not found" });
            return Ok(new { Success = true, Message = "Leave balance entry deleted successfully" });
        }

        #endregion

        #region Notifications

        [HttpGet("notifications/unread")]
        [Authorize]
        public async Task<IActionResult> GetUnreadNotifications()
        {
            if (!User.TryGetEmpId(out int empId))
                return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

            var data = await _service.GetUnreadNotificationsAsync(empId);
            return Ok(new { Success = true, Data = data });
        }

        [HttpPut("notifications/{id}/read")]
        [Authorize]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            if (!User.TryGetEmpId(out int empId))
                return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

            await _service.MarkNotificationReadAsync(id, empId);
            return Ok(new { Success = true, Message = "Marked as read" });
        }

        #endregion

        #region Payroll – Salary Structure, Processing, Payslip & Deductions

        // POST api/payroll/salary/set
        [HttpPost("salary/set")]
        [RequirePermission("Payroll", "Manage")]
        public async Task<IActionResult> SetSalary([FromBody] EmployeeSalaryRequestDto request)
        {
            var salId = await _service.SetEmployeeSalaryAsync(request);
            return Ok(new { Success = true, Message = "Salary structure saved successfully", SalId = salId });
        }

        // GET api/payroll/salary/{empId}
        [HttpGet("salary/{empId}")]
        [RequirePermission("Payroll", "View")]
        public async Task<IActionResult> GetSalary(int empId)
        {
            var data = await _service.GetEmployeeSalaryAsync(empId);
            if (data == null)
                return NotFound(new { Success = false, Message = "Salary structure not found for this employee" });
            return Ok(new { Success = true, Data = data });
        }

        // GET api/payroll/structures
        [HttpGet("structures")]
        [RequirePermission("Payroll", "View")]
        public async Task<IActionResult> GetStructures()
        {
            var data = await _service.GetSalaryStructuresAsync();
            return Ok(new { Success = true, Data = data });
        }

        // ── Payroll Processing ────────────────────────────────

        // POST api/payroll/generate
        [HttpPost("generate")]
        [RequirePermission("Payroll", "Manage")]
        public async Task<IActionResult> GeneratePayroll([FromBody] PayrollGenerateRequestDto request)
        {
            var payrollId = await _service.GeneratePayrollAsync(request);
            return Ok(new { Success = true, Message = "Payroll generated successfully", PayrollId = payrollId });
        }

        // GET api/payroll/months
        [HttpGet("months")]
        [RequirePermission("Payroll", "View")]
        public async Task<IActionResult> GetPayrollMonths()
        {
            var data = await _service.GetPayrollMonthsAsync();
            return Ok(new { Success = true, Data = data });
        }

        // GET api/payroll/details?month=6&year=2026&empId=
        [HttpGet("details")]
        [RequirePermission("Payroll", "View")]
        public async Task<IActionResult> GetPayrollDetails(
            [FromQuery] int month,
            [FromQuery] int year,
            [FromQuery] int? empId)
        {
            var data = await _service.GetPayrollDetailsAsync(month, year, empId);
            return Ok(new { Success = true, Data = data });
        }

        // POST api/payroll/finalize
        [HttpPost("finalize")]
        [RequirePermission("Payroll", "Manage")]
        public async Task<IActionResult> FinalizePayroll([FromBody] PayrollFinalizeRequestDto request)
        {
            if (request.ApprovedBy <= 0)
            {
                var empIdClaim = User.FindFirst("emp_id")?.Value;
                if (int.TryParse(empIdClaim, out int empId))
                    request.ApprovedBy = empId;
            }

            var count = await _service.FinalizePayrollAsync(request);
            return Ok(new { Success = true, Message = $"Payroll finalized for {count} employees" });
        }

        // POST api/payroll/markpaid?month=6&year=2026
        [HttpPost("markpaid")]
        [RequirePermission("Payroll", "Manage")]
        public async Task<IActionResult> MarkPaid(
            [FromQuery] int month,
            [FromQuery] int year)
        {
            var result = await _service.MarkPaidAsync(month, year);
            return Ok(new { Success = result, Message = "Payroll marked as paid" });
        }

        // ── Payslip ───────────────────────────────────────────

        // GET api/payroll/payslip/{empId}?month=6&year=2026
        [HttpGet("payslip/{empId}")]
        public async Task<IActionResult> GetPayslip(
            int empId,
            [FromQuery] int month,
            [FromQuery] int year)
        {
            var data = await _service.GetPayslipAsync(empId, month, year);
            if (data == null)
                return NotFound(new { Success = false, Message = "Payslip not found" });
            return Ok(new { Success = true, Data = data });
        }

        // ── Salary Deductions (Penalties) ─────────────────────

        // POST api/payroll/deductions/add
        [HttpPost("deductions/add")]
        [RequirePermission("Payroll", "Manage")]
        public async Task<IActionResult> AddDeduction([FromBody] SalaryDeductionRequestDto request)
        {
            if (request.CreatedBy <= 0)
            {
                var empIdClaim = User.FindFirst("emp_id")?.Value;
                if (int.TryParse(empIdClaim, out int empId))
                    request.CreatedBy = empId;
            }

            var deductionId = await _service.AddDeductionAsync(request);
            return Ok(new { Success = true, Message = "Deduction added successfully", DeductionId = deductionId });
        }

        // PATCH api/payroll/deductions/action
        [HttpPatch("deductions/action")]
        [RequirePermission("Payroll", "Manage")]
        public async Task<IActionResult> DeductionAction([FromBody] SalaryDeductionActionDto request)
        {
            if (request.ApprovedBy <= 0)
            {
                var empIdClaim = User.FindFirst("emp_id")?.Value;
                if (int.TryParse(empIdClaim, out int empId))
                    request.ApprovedBy = empId;
            }

            var result = await _service.DeductionActionAsync(request);
            if (!result)
                return NotFound(new { Success = false, Message = "Deduction not found" });

            return Ok(new { Success = true, Message = $"Deduction {request.Status} successfully" });
        }

        // GET api/payroll/deductions?empId=&month=&year=&status=
        [HttpGet("deductions")]
        [RequirePermission("Payroll", "View")]
        public async Task<IActionResult> GetDeductions([FromQuery] int? empId, [FromQuery] int? month, [FromQuery] int? year, [FromQuery] string? status)
        {
            var data = await _service.GetDeductionsAsync(empId, month, year, status);
            return Ok(new { Success = true, Data = data });
        }

        // GET api/admin/salary/all
        [HttpGet("salary/all")]
        [RequirePermission("Payroll", "View")]
        public async Task<IActionResult> GetAllEmployeeSalaries()
        {
            var data = await _service.GetAllEmployeeSalariesAsync();
            return Ok(new { Success = true, Data = data });
        }

        // DELETE api/payroll/salary/{salId}
        [HttpDelete("salary/{salId}")]
        [RequirePermission("Payroll", "Manage")]
        public async Task<IActionResult> DeleteSalary(int salId)
        {
            var result = await _service.DeleteEmployeeSalaryAsync(salId);
            if (!result)
                return NotFound(new { Success = false, Message = "Salary record not found" });

            return Ok(new { Success = true, Message = "Salary structure deleted successfully" });
        }

        // DELETE api/admin/payroll/{payrollId}
        [HttpDelete("payroll/{payrollId:int}")]
        [RequirePermission("Payroll", "Delete")]
        public async Task<IActionResult> DeletePayrollMonth(int payrollId)
        {
            var result = await _service.DeletePayrollMonthAsync(payrollId);

            return result switch
            {
                PayrollDeleteResult.NotFound => NotFound(new { Success = false, Message = "Payroll month not found" }),
                PayrollDeleteResult.Locked => BadRequest(new { Success = false, Message = "Finalized or paid payroll cannot be deleted" }),
                _ => Ok(new { Success = true, Message = "Payroll month deleted successfully" })
            };
        }

        #endregion

        #region Employee Loans / Advances (CRUD + Approval + Closure)

        // POST api/payroll/loans
        [HttpPost("loans")]
        [RequirePermission("Loan", "Create")]
        public async Task<IActionResult> CreateLoan([FromBody] LoanRequestDto request)
        {
            var loanId = await _service.CreateLoanAsync(request);
            return Ok(new { Success = true, Message = "Loan/Advance request created successfully", LoanId = loanId });
        }

        // GET api/payroll/loans/employee/{empId}
        [HttpGet("loans/employee/{empId}")]
        [RequirePermission("Loan", "View")]
        public async Task<IActionResult> GetLoansByEmp(int empId)
        {
            var data = await _service.GetLoansByEmpAsync(empId);
            return Ok(new { Success = true, Data = data });
        }

        // GET api/payroll/loans?status=Active
        [HttpGet("loans")]
        [RequirePermission("Loan", "View")]
        public async Task<IActionResult> GetAllLoans([FromQuery] string? status)
        {
            var data = await _service.GetAllLoansAsync(status);
            return Ok(new { Success = true, Data = data });
        }

        // PATCH api/payroll/loans/action
        [HttpPatch("loans/action")]
        [RequirePermission("Loan", "Approve")]
        public async Task<IActionResult> LoanAction([FromBody] LoanActionDto request)
        {
            if (request.ApprovedBy <= 0)
            {
                var empIdClaim = User.FindFirst("emp_id")?.Value;
                if (int.TryParse(empIdClaim, out int empId))
                    request.ApprovedBy = empId;
            }

            var result = await _service.LoanActionAsync(request);
            return Ok(new { Success = result, Message = $"Loan {request.Status} successfully" });
        }

        // PATCH api/payroll/loans/close
        [HttpPatch("loans/close")]
        [RequirePermission("Loan", "Close")]
        public async Task<IActionResult> CloseLoan([FromBody] LoanCloseDto request)
        {
            var result = await _service.CloseLoanAsync(request);
            return Ok(new { Success = result, Message = "Loan closed successfully" });
        }

        #endregion

        #region Overtime – Requests & Approval
        // (Place in Attendance controller, alongside regularization endpoints)

        // POST api/attendance/overtime
        [HttpPost("overtime")]
        public async Task<IActionResult> CreateOvertime([FromBody] OvertimeRequestDto request)
        {
            var otId = await _service.CreateOvertimeAsync(request);
            return Ok(new { Success = true, Message = "Overtime request submitted successfully", OtId = otId });
        }

        // GET api/attendance/overtime?empId=&status=&fromDate=&toDate=
        [HttpGet("overtime")]
        [RequirePermission("Overtime", "View")]
        public async Task<IActionResult> GetAllOvertime(
            [FromQuery] int? empId,
            [FromQuery] string? status,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var data = await _service.GetAllOvertimeAsync(empId, status, fromDate, toDate);
            return Ok(new { Success = true, Data = data });
        }

        // PATCH api/attendance/overtime/action
        [HttpPatch("overtime/action")]
        [RequirePermission("Overtime", "Approve")]
        public async Task<IActionResult> OvertimeAction([FromBody] OvertimeActionDto request)
        {
            if (request.ApprovedBy <= 0)
            {
                var empIdClaim = User.FindFirst("emp_id")?.Value;
                if (int.TryParse(empIdClaim, out int empId))
                    request.ApprovedBy = empId;
            }

            var result = await _service.OvertimeActionAsync(request);
            return Ok(new { Success = result, Message = $"Overtime request {request.Status} successfully" });
        }

        #endregion

        #region Attendance – Late Mark Rule Configuration
        // (Place in Payroll or Attendance controller — your call)

        // POST api/payroll/late-mark-rule
        [HttpPost("late-mark-rule")]
        [RequirePermission("LateMarkRule", "Create")]
        public async Task<IActionResult> CreateLateMarkRule([FromBody] LateMarkRuleRequestDto request)
        {
            var ruleId = await _service.CreateLateMarkRuleAsync(request);
            return Ok(new { Success = true, Message = "Late mark rule saved successfully", RuleId = ruleId });
        }

        // GET api/payroll/late-mark-rule/active
        [HttpGet("late-mark-rule/active")]
        public async Task<IActionResult> GetActiveLateMarkRule()
        {
            var data = await _service.GetActiveLateMarkRuleAsync();
            if (data == null)
                return NotFound(new { Success = false, Message = "No active late mark rule configured" });
            return Ok(new { Success = true, Data = data });
        }

        // GET api/payroll/late-mark-rule/history
        [HttpGet("late-mark-rule/history")]
        [RequirePermission("LateMarkRule", "View")]
        public async Task<IActionResult> GetAllLateMarkRules()
        {
            var data = await _service.GetAllLateMarkRulesAsync();
            return Ok(new { Success = true, Data = data });
        }

        #endregion

        #region Recruitment – Job Requisition (Create + Approval Workflow)

        // POST api/recruitment/requisitions
        [HttpPost("requisitions")]
        [RequirePermission("Requisition", "Create")]
        public async Task<IActionResult> CreateRequisition([FromBody] JobRequisitionRequestDto request)
        {
            var id = await _service.CreateRequisitionAsync(request);
            return Ok(new { Success = true, Message = "Requisition submitted successfully", RequisitionId = id });
        }

        // PATCH api/recruitment/requisitions/action
        [HttpPatch("requisitions/action")]
        [RequirePermission("Requisition", "Approve")]
        public async Task<IActionResult> ActionRequisition([FromBody] JobRequisitionActionDto request)
        {
            var result = await _service.ActionRequisitionAsync(request);
            if (!result)
                return NotFound(new { Success = false, Message = "Requisition not found" });
            return Ok(new { Success = true, Message = $"Requisition {request.Status} at {request.Stage} stage" });
        }

        // GET api/recruitment/requisitions?status=Pending
        [HttpGet("requisitions")]
        [RequirePermission("Requisition", "View")]
        public async Task<IActionResult> GetAllRequisitions([FromQuery] string? status)
        {
            var data = await _service.GetAllRequisitionsAsync(status);
            return Ok(new { Success = true, Data = data });
        }

        // GET api/recruitment/requisitions/5
        [HttpGet("requisitions/{id}")]
        [RequirePermission("Requisition", "View")]
        public async Task<IActionResult> GetRequisitionById(int id)
        {
            var data = await _service.GetRequisitionByIdAsync(id);
            if (data == null)
                return NotFound(new { Success = false, Message = "Requisition not found" });
            return Ok(new { Success = true, Data = data });
        }

        #endregion

        #region Recruitment – Job Posting (Public Career Page + Reports)

        [HttpPost("postings")]
        [RequirePermission("JobPosting", "Create")]
        public async Task<IActionResult> CreateJobPosting([FromBody] JobPostingRequestDto request)
        {
            request.CreatedBy = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            var id = await _service.CreateJobPostingAsync(request);
            return Ok(new { Success = true, Message = "Job posted successfully", PostingId = id });
        }
        // PUT api/recruitment/postings
        [HttpPut("postings")]
        [RequirePermission("JobPosting", "Update")]
        public async Task<IActionResult> UpdateJobPosting([FromBody] JobPostingUpdateRequestDto request)
        {
            var updated = await _service.UpdateJobPostingAsync(request);
            if (!updated)
                return NotFound(new { Success = false, Message = "Job posting not found" });
            return Ok(new { Success = true, Message = "Job posting updated successfully" });
        }

        // GET api/recruitment/postings?publishedOnly=true  (public career page)
        [HttpGet("postings")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllJobPostings([FromQuery] bool? publishedOnly)
        {
            var data = await _service.GetAllJobPostingsAsync(publishedOnly);
            return Ok(new { Success = true, Data = data });
        }

        // GET api/recruitment/postings/5  (public)
        [HttpGet("postings/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetJobPostingById(int id)
        {
            var data = await _service.GetJobPostingByIdAsync(id);
            if (data == null)
                return NotFound(new { Success = false, Message = "Job posting not found" });
            return Ok(new { Success = true, Data = data });
        }

        // Recruitment Status Report
        // GET api/admin/reports/recruitment-status?fromDate=&toDate=

        [HttpGet("reports/recruitment-status")]
        [RequirePermission("JobPosting", "View")]
        public async Task<IActionResult> GetRecruitmentStatusReport(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var data = await _service.GetRecruitmentStatusReportAsync(fromDate, toDate);
            return Ok(new { Success = true, Data = data });
        }

        #endregion

        #region Recruitment – Candidate Application (Public)

        // POST api/recruitment/apply  (public — candidate facing)
        [HttpPost("apply")]
        [AllowAnonymous]
        public async Task<IActionResult> Apply([FromBody] CandidateApplicationRequestDto request)
        {
            var (id, applicationCode) = await _service.ApplyAsync(request);
            return Ok(new
            {
                Success = true,
                Message = "Application submitted successfully. Acknowledgement email sent.",
                CandidateId = id,
                ApplicationCode = applicationCode
            });
        }

        #endregion

        #region Recruitment – Candidate Search & Status Update

        // GET api/recruitment/candidates?status=Shortlisted&jobPostingId=3
        [HttpGet("candidates")]
        [RequirePermission("Candidate", "View")]
        public async Task<IActionResult> SearchCandidates([FromQuery] CandidateSearchRequestDto filter)
        {
            var data = await _service.SearchCandidatesAsync(filter);
            return Ok(new { Success = true, Data = data });
        }

        // GET api/recruitment/candidates/5
        [HttpGet("candidates/{id}")]
        [RequirePermission("Candidate", "View")]
        public async Task<IActionResult> GetCandidateById(int id)
        {
            var data = await _service.GetCandidateByIdAsync(id);
            if (data == null)
                return NotFound(new { Success = false, Message = "Candidate not found" });
            return Ok(new { Success = true, Data = data });
        }

        // PATCH api/recruitment/candidates/status
        [HttpPatch("candidates/status")]
        [RequirePermission("Candidate", "Update")]
        public async Task<IActionResult> UpdateCandidateStatus([FromBody] CandidateStatusUpdateDto request)
        {
            var updated = await _service.UpdateCandidateStatusAsync(request);
            if (!updated)
                return NotFound(new { Success = false, Message = "Candidate not found" });
            return Ok(new { Success = true, Message = $"Candidate status updated to {request.Status}" });
        }

        #endregion

        #region Recruitment – Interview Scheduling, Feedback & Selection Approval

        // POST api/recruitment/interviews
        [HttpPost("interviews")]
        [RequirePermission("Interview", "Create")]
        public async Task<IActionResult> ScheduleInterview([FromBody] InterviewScheduleRequestDto request)
        {
            var id = await _service.ScheduleInterviewAsync(request);
            return Ok(new { Success = true, Message = "Interview scheduled successfully", InterviewId = id });
        }

        // PATCH api/recruitment/interviews/feedback
        [HttpPatch("interviews/feedback")]
        [RequirePermission("Interview", "Update")]
        public async Task<IActionResult> SubmitInterviewFeedback([FromBody] InterviewFeedbackRequestDto request)
        {
            var updated = await _service.SubmitInterviewFeedbackAsync(request);

            return Ok(new { Success = true, Message = "Feedback submitted successfully" });
        }

        // GET api/recruitment/interviews/candidate/5
        // NOTE: DB me "Interview,View" permission add karna padega (gap tha) — see migration doc.
        [HttpGet("interviews/candidate/{candidateId}")]
        [RequirePermission("Interview", "View")]
        public async Task<IActionResult> GetInterviewsByCandidate(int candidateId)
        {
            var data = await _service.GetInterviewsByCandidateAsync(candidateId);
            return Ok(new { Success = true, Data = data });
        }

        // PATCH api/recruitment/interviews/selection-approval
        [HttpPatch("interviews/selection-approval")]
        [RequirePermission("Interview", "Approve")]
        public async Task<IActionResult> SelectionApproval([FromBody] InterviewSelectionApprovalDto request)
        {
            if (request.ApprovedBy <= 0)
            {
                var empIdClaim = User.FindFirst("emp_id")?.Value;
                if (int.TryParse(empIdClaim, out int empId))
                    request.ApprovedBy = empId;
            }

            var result = await _service.SelectionApprovalAsync(request);
            if (!result)
                return NotFound(new { Success = false, Message = "Candidate not found" });
            return Ok(new { Success = true, Message = $"Candidate {request.Status} successfully" });
        }

        #endregion

        #region Recruitment – Offer Letter & Joining Confirmation

        // POST api/recruitment/offers
        [HttpPost("offers")]
        [RequirePermission("Offer", "Create")]
        public async Task<IActionResult> CreateOffer([FromBody] OfferCreateRequestDto request)
        {
            var id = await _service.CreateOfferAsync(request);
            return Ok(new { Success = true, Message = "Offer created successfully", OfferId = id });
        }

        // PATCH api/recruitment/offers/action
        [HttpPatch("offers/action")]
        [RequirePermission("Offer", "Update")]
        public async Task<IActionResult> ActionOffer([FromBody] OfferActionDto request)
        {
            var updated = await _service.OfferActionAsync(request);   // was ActionOfferAsync
            if (!updated)
                return NotFound(new { Success = false, Message = "Offer not found" });
            return Ok(new { Success = true, Message = $"Offer marked as {request.Status}" });
        }

        // GET api/recruitment/offers/candidate/5
        [HttpGet("offers/candidate/{candidateId}")]
        [RequirePermission("Offer", "View")]
        public async Task<IActionResult> GetOfferByCandidate(int candidateId)
        {
            var data = await _service.GetOfferByCandidateAsync(candidateId);
            if (data == null)
                return NotFound(new { Success = false, Message = "Offer not found" });
            return Ok(new { Success = true, Data = data });
        }


        [HttpPost("joining/confirm")]
        [RequirePermission("Joining", "Create")]
        public async Task<IActionResult> ConfirmJoining(JoiningConfirmationRequestDto request)
        {
            var creatorRole = User.FindFirst(ClaimTypes.Role)?.Value
                ?? throw new UnauthorizedAccessException("Role claim missing.");

            var result = await _service.ConfirmJoiningAndConvertAsync(request, creatorRole);
            return Ok(new { Success = true, Data = result });
        }
        #endregion

        #region Employee Credential Reveal (Secret-Key Protected)

        [HttpPost("employees/{empId}/reveal-credentials")]
        [RequirePermission("Credential", "Manage")]
        public async Task<IActionResult> RevealCredentials(int empId, RevealCredentialsRequestDto request)
        {
            try
            {
                var (username, password) = await _service.RevealEmployeeCredentialsAsync(empId, request.SecretKey);
                return Ok(new { Success = true, Data = new { username, password } });
            }
            catch (UnauthorizedAccessException)
            {
                return Ok(new { Success = false, Message = "Invalid key." });
            }
        }
        #endregion

        #region Issue Offer Letter and Appointment Letter

        // GET api/admin/candidates/5/offer-letter
        [HttpGet("candidates/{candidateId}/offer-letter")]
        [RequirePermission("Letter", "Generate")]
        public async Task<IActionResult> GetOfferLetter(int candidateId)
        {
            var bytes = await _service.GenerateOfferLetterAsync(candidateId);
            if (bytes == null)
                return NotFound(new { Success = false, Message = "Offer not found for this candidate" });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"Offer_Letter_{candidateId}.docx");
        }

        // GET api/admin/candidates/5/appointment-letter
        [HttpGet("candidates/{candidateId}/appointment-letter")]
        [RequirePermission("Letter", "Generate")]
        public async Task<IActionResult> GetAppointmentLetter(int candidateId)
        {
            var bytes = await _service.GenerateAppointmentLetterAsync(candidateId);
            if (bytes == null)
                return NotFound(new { Success = false, Message = "Offer not found for this candidate" });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"Appointment_Letter_{candidateId}.docx");
        }

        // GET api/admin/candidates/5/regularization-letter?effectiveDate=2026-08-08
        [HttpGet("candidates/{candidateId}/regularization-letter")]
        [RequirePermission("Letter", "Generate")]
        public async Task<IActionResult> GetRegularizationLetter(int candidateId, [FromQuery] DateTime effectiveDate)
        {
            var bytes = await _service.GenerateRegularizationLetterAsync(candidateId, effectiveDate);
            if (bytes == null)
                return NotFound(new { Success = false, Message = "Employee not found for this candidate" });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"Regularization_Letter_{candidateId}.docx");
        }

        // GET api/admin/candidates/5/relieving-letter
        [HttpGet("candidates/{candidateId}/relieving-letter")]
        [RequirePermission("Letter", "Generate")]
        public async Task<IActionResult> GetRelievingLetter(int candidateId)
        {
            var bytes = await _service.GenerateRelievingLetterAsync(candidateId);
            if (bytes == null)
                return NotFound(new { Success = false, Message = "Employee not found or exit details missing" });

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"Relieving_Letter_{candidateId}.docx");
        }

        #endregion

        //#region Announcements

        //// POST api/admin/announcements
        //[HttpPost("announcements")]
        //[RequirePermission("Announcement", "Create")]
        //public async Task<IActionResult> CreateAnnouncement([FromBody] AnnouncementCreateDto request)
        //{
        //    if (!User.TryGetEmpId(out int createdBy))
        //        return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

        //    var createdByName = User.Identity?.Name ?? User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin";

        //    var id = await _service.CreateAnnouncementAsync(request, createdBy, createdByName);
        //    return Ok(new { Success = true, Message = "Announcement published successfully", Data = new { AnnouncementId = id } });
        //}

        //// GET api/admin/announcements/active  (employee dashboard feed)
        //[HttpGet("announcements/active")]
        //[Authorize]
        //public async Task<IActionResult> GetActiveAnnouncements()
        //{
        //    if (!User.TryGetEmpId(out int empId))
        //        return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

        //    var data = await _service.GetActiveAnnouncementsAsync(empId);
        //    return Ok(new { Success = true, Data = data });
        //}

        //// PUT api/admin/announcements/{id}/read
        //[HttpPut("announcements/{id}/read")]
        //[Authorize]
        //public async Task<IActionResult> MarkAnnouncementRead(int id)
        //{
        //    if (!User.TryGetEmpId(out int empId))
        //        return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

        //    await _service.MarkAnnouncementReadAsync(id, empId);
        //    return Ok(new { Success = true, Message = "Marked as read" });
        //}

        //// GET api/admin/announcements  (CMD manage view — active + deleted history)
        //[HttpGet("announcements")]
        //[RequirePermission("Announcement", "ViewAll")]
        //public async Task<IActionResult> GetAllAnnouncements()
        //{
        //    if (!User.TryGetEmpId(out int createdBy))
        //        return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

        //    var data = await _service.GetAllAnnouncementsAsync(createdBy);
        //    return Ok(new { Success = true, Data = data });
        //}

        //// DELETE api/admin/announcements/{id}
        //[HttpDelete("announcements/{id}")]
        //[RequirePermission("Announcement", "Delete")]
        //public async Task<IActionResult> DeleteAnnouncement(int id)
        //{
        //    var deleted = await _service.DeleteAnnouncementAsync(id);
        //    if (!deleted)
        //        return NotFound(new { Success = false, Message = "Announcement not found" });

        //    return Ok(new { Success = true, Message = "Announcement deleted successfully" });
        //}

        //#endregion

        #region Announcements

        // POST api/admin/announcements
        [HttpPost("announcements")]
        [RequirePermission("Announcement", "Create")]
        public async Task<IActionResult> CreateAnnouncement([FromBody] AnnouncementCreateDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { Success = false, Message = "Invalid request" });

            if (!User.TryGetEmpId(out int createdBy))
                return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

            var createdByName = User.Identity?.Name
                ?? User.FindFirst(ClaimTypes.Name)?.Value
                ?? "Admin";

            try
            {
                var id = await _service.CreateAnnouncementAsync(request, createdBy, createdByName);
                return Ok(new
                {
                    Success = true,
                    Message = "Announcement published successfully",
                    Data = new { AnnouncementId = id }
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { Success = false, Message = ex.Message });
            }
        }

        // GET api/admin/announcements/active  
        [HttpGet("announcements/active")]
        [Authorize]
        public async Task<IActionResult> GetActiveAnnouncements()
        {
            if (!User.TryGetEmpId(out int empId))
                return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

            var data = await _service.GetActiveAnnouncementsAsync(empId);
            return Ok(new { Success = true, Data = data });
        }

        // PUT api/admin/announcements/{id}/read
        [HttpPut("announcements/{id}/read")]
        [Authorize]
        public async Task<IActionResult> MarkAnnouncementRead(int id)
        {
            if (!User.TryGetEmpId(out int empId))
                return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

            await _service.MarkAnnouncementReadAsync(id, empId);
            return Ok(new { Success = true, Message = "Marked as read" });
        }

        // GET api/admin/announcements  
        [HttpGet("announcements")]
        [RequirePermission("Announcement", "ViewAll")]
        public async Task<IActionResult> GetAllAnnouncements()
        {
            if (!User.TryGetEmpId(out int createdBy))
                return Unauthorized(new { Success = false, Message = "Invalid token — emp_id missing" });

            var data = await _service.GetAllAnnouncementsAsync(createdBy);
            return Ok(new { Success = true, Data = data });
        }

        // DELETE api/admin/announcements/{id}
        [HttpDelete("announcements/{id}")]
        [RequirePermission("Announcement", "Delete")]
        public async Task<IActionResult> DeleteAnnouncement(int id)
        {
            var deleted = await _service.DeleteAnnouncementAsync(id);
            if (!deleted)
                return NotFound(new { Success = false, Message = "Announcement not found" });

            return Ok(new { Success = true, Message = "Announcement deleted successfully" });
        }

        #endregion
    }
}