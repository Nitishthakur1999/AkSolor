import { useState, useEffect, useRef } from "react";
import * as XLSX from "xlsx";
import { adminService } from "@/services/adminService";

const inputClass = "w-full px-4 py-2.5 rounded-xl border border-slate-200 text-sm font-medium focus:outline-none focus:border-amber-400 focus:ring-1 focus:ring-amber-400 bg-white shadow-sm";
const labelClass = "block text-[11px] font-bold text-slate-500 uppercase tracking-wide mb-1.5 ml-1";

const formatDate = (v) => (v ? String(v).split("T")[0] : "-");
const formatTime = (v) => (v ? v.toString().slice(0, 5) : "-");
const formatCurrency = (v) =>
    v != null ? `₹${Number(v).toLocaleString("en-IN", { maximumFractionDigits: 2 })}` : "-";

// Local date (toISOString would shift the day in IST)
const toInputDate = (d) =>
    `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;

// Backend may send camelCase or PascalCase
const getData = (res) => {
    if (!(res?.success ?? res?.Success)) throw new Error(res?.message ?? res?.Message ?? "Unable to load report.");
    const data = res?.data ?? res?.Data;
    return Array.isArray(data) ? data : [];
};

const BADGE = {
    present: "bg-emerald-50 text-emerald-700 ring-emerald-600/20",
    approved: "bg-emerald-50 text-emerald-700 ring-emerald-600/20",
    absent: "bg-rose-50 text-rose-700 ring-rose-600/20",
    rejected: "bg-rose-50 text-rose-700 ring-rose-600/20",
    "half-day": "bg-amber-50 text-amber-700 ring-amber-600/20",
    pending: "bg-amber-50 text-amber-700 ring-amber-600/20",
    holiday: "bg-blue-50 text-blue-700 ring-blue-600/20",
    weekoff: "bg-blue-50 text-blue-700 ring-blue-600/20",
};

const Chip = ({ className, children }) => (
    <span className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-bold ring-1 ring-inset ${className}`}>{children}</span>
);

const Muted = () => <span className="text-slate-300">—</span>;

const DateCell = ({ value }) => {
    if (!value || value === "-") return <Muted />;
    const [y, m, d] = value.split("-").map(Number);
    const date = new Date(y, m - 1, d);
    return (
        <div>
            <p className="font-bold text-slate-800">{date.toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric" })}</p>
            <p className="text-[11px] font-medium text-slate-400">{date.toLocaleDateString("en-GB", { weekday: "long" })}</p>
        </div>
    );
};

// Only changes how a value looks on screen; Excel export keeps the raw value
const renderCell = (header, value) => {
    if (value == null || value === "" || value === "-") return <Muted />;
    if (["Date", "From", "To"].includes(header)) return <DateCell value={value} />;
    if (header === "Status") {
        return (
            <Chip className={BADGE[String(value).toLowerCase()] ?? "bg-slate-50 text-slate-600 ring-slate-500/20"}>
                <span className="w-1.5 h-1.5 rounded-full bg-current" />{value}
            </Chip>
        );
    }
    if (header === "Check In" || header === "Check Out") return <span className="font-mono font-semibold text-slate-700">{value}</span>;
    if (header === "Late (min)") {
        if (!Number(value)) return <Muted />;
        return <Chip className={Number(value) > 30 ? "bg-rose-50 text-rose-700 ring-rose-600/20" : "bg-amber-50 text-amber-700 ring-amber-600/20"}>{value} min</Chip>;
    }
    if (header === "Overtime (hrs)") {
        return Number(value) ? <Chip className="bg-emerald-50 text-emerald-700 ring-emerald-600/20">+{value} hrs</Chip> : <Muted />;
    }
    if (header === "Net Salary") return <span className="font-mono font-black text-emerald-700">{value}</span>;
    return value;
};

const Section = ({ title, icon, headers, rows, summary = "" }) => (
    <div className="border border-slate-200 rounded-2xl overflow-hidden shadow-sm bg-white">
        <div className="flex flex-wrap items-center justify-between gap-3 px-5 py-3.5 border-b border-slate-200">
            <div className="flex items-center gap-3">
                <span className="w-9 h-9 rounded-xl bg-[#0b2836] text-amber-400 flex items-center justify-center"><i className={icon} /></span>
                <h3 className="text-sm font-bold text-slate-800">{title}</h3>
                <Chip className="bg-slate-50 text-slate-500 ring-slate-500/20">{rows.length} records</Chip>
            </div>
            {summary && <p className="text-xs font-semibold text-slate-500">{summary}</p>}
        </div>
        {rows.length === 0 ? (
            <div className="py-10 text-center text-slate-400">
                <i className="fa-solid fa-folder-open text-2xl text-slate-300" />
                <p className="text-sm font-medium mt-2">No records found</p>
            </div>
        ) : (
            <div className="max-h-[460px] overflow-auto print:max-h-none print:overflow-visible">
                <table className="w-full text-left text-sm whitespace-nowrap">
                    <thead className="sticky top-0 z-10 bg-slate-100 print:static">
                        <tr>
                            {headers.map((h) => <th key={h} className="px-5 py-3 text-[10px] font-bold uppercase tracking-widest text-slate-500">{h}</th>)}
                        </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100 text-slate-700">
                        {rows.map((row, i) => (
                            <tr key={i} className="even:bg-slate-50/60 hover:bg-amber-50/60 transition-colors break-inside-avoid">
                                {row.map((cell, j) => <td key={j} className="px-5 py-2.5">{renderCell(headers[j], cell)}</td>)}
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        )}
    </div>
);

export default function EmployeeSingleReport({ onPrint }) {
    const today = new Date();
    const [employees, setEmployees] = useState([]);
    const [empId, setEmpId] = useState("");
    const [fromDate, setFromDate] = useState(toInputDate(new Date(today.getFullYear(), today.getMonth(), 1)));
    const [toDate, setToDate] = useState(toInputDate(today));
    const [month, setMonth] = useState(today.getMonth() + 1);
    const [year, setYear] = useState(today.getFullYear());
    const [report, setReport] = useState(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState(null);
    const requestIdRef = useRef(0);

    useEffect(() => {
        adminService
            .getEmployeeReportData({ departmentId: "", roleId: "", status: "", designationId: "" })
            .then((res) => setEmployees(getData(res)))
            .catch((err) => setError(err.message));
    }, []);

    // Old result must not stay on screen after a filter changes
    const change = (setter) => (e) => {
        requestIdRef.current++;
        setter(e.target.value);
        setReport(null);
        setError(null);
        setLoading(false);
    };

    const loadReport = async () => {
        const employee = employees.find((e) => String(e.empId) === String(empId));
        if (!employee) return setError("Please select an employee.");

        const requestId = ++requestIdRef.current;
        setLoading(true);
        setError(null);
        setReport(null);

        try {
            const [att, leave, payroll] = await Promise.all([
                adminService.getAttendanceReportData({ empId: employee.empId, status: "", fromDate, toDate }),
                adminService.getLeaveReportData({ empId: employee.empId, status: "", month: "", year: Number(year) }),
                adminService.getPayrollReportData({ empId: employee.empId, month: Number(month), year: Number(year) }),
            ]);
            if (requestId !== requestIdRef.current) return;

            // Extra safety: keep only the selected employee's rows
            const own = (res) => getData(res).filter((r) => r.empCode === employee.empCode);
            setReport({ employee, attendance: own(att), leave: own(leave), payroll: own(payroll) });
        } catch (err) {
            if (requestId !== requestIdRef.current) return;
            console.error("Employee report failed:", err);
            setError(err.message || "Something went wrong while loading the report.");
        } finally {
            if (requestId === requestIdRef.current) setLoading(false);
        }
    };

    const countStatus = (status) => report.attendance.filter((r) => r.status === status).length;

    const sum = (key) => report?.attendance.reduce((total, r) => total + Number(r[key] || 0), 0) ?? 0;
    const totalLate = sum("lateMinutes");
    const totalOvertime = sum("overtimeHours");

    const profile = report && [
        ["Emp Code", report.employee.empCode],
        ["Name", report.employee.fullName],
        ["Department", report.employee.deptName],
        ["Designation", report.employee.desigName],
        ["Role", report.employee.roleName],
        ["Joining Date", formatDate(report.employee.dateOfJoining)],
        ["Status", report.employee.employmentStatus],
        ["Mobile", report.employee.mobile],
        ["Email", report.employee.officialEmail],
    ];

    const attendanceHeaders = ["Date", "Check In", "Check Out", "Status", "Late (min)", "Overtime (hrs)"];
    const attendanceRows = report?.attendance.map((r) => [formatDate(r.attDate), formatTime(r.checkIn), formatTime(r.checkOut), r.status, r.lateMinutes ?? 0, r.overtimeHours ?? 0]);
    const leaveHeaders = ["Leave Type", "From", "To", "Days", "Status", "Approved By"];
    const leaveRows = report?.leave.map((r) => [r.leaveName, formatDate(r.fromDate), formatDate(r.toDate), r.totalDays, r.status, r.approvedByName]);
    const payrollHeaders = ["Present", "Absent", "Gross Earning", "Total Deduction", "Net Salary", "Status"];
    const payrollRows = report?.payroll.map((r) => [r.presentDays, r.absentDays, formatCurrency(r.grossEarning), formatCurrency(r.totalDeduction), formatCurrency(r.netSalary), r.status]);

    const exportExcel = () => {
        const workbook = XLSX.utils.book_new();
        const addSheet = (name, rows) => XLSX.utils.book_append_sheet(workbook, XLSX.utils.aoa_to_sheet(rows), name);
        addSheet("Profile", profile);
        addSheet("Attendance", [attendanceHeaders, ...attendanceRows]);
        addSheet("Leave", [leaveHeaders, ...leaveRows]);
        addSheet("Payroll", [payrollHeaders, ...payrollRows]);
        XLSX.writeFile(workbook, `${report.employee.empCode}_Report_${Date.now()}.xlsx`);
    };

    return (
        <div className="space-y-5">
            <div className="flex flex-wrap gap-4 items-end bg-slate-50/50 p-5 rounded-2xl border border-slate-100 print:hidden">
                <div className="flex-[2] min-w-[240px]">
                    <label className={labelClass}>Employee</label>
                    <select className={inputClass} value={empId} onChange={change(setEmpId)}>
                        <option value="">Select Employee</option>
                        {employees.map((e) => <option key={e.empId} value={e.empId}>{e.empCode} - {e.fullName}</option>)}
                    </select>
                </div>
                <div className="flex-1 min-w-[150px]">
                    <label className={labelClass}>Attendance From</label>
                    <input type="date" className={inputClass} value={fromDate} onChange={change(setFromDate)} />
                </div>
                <div className="flex-1 min-w-[150px]">
                    <label className={labelClass}>Attendance To</label>
                    <input type="date" className={inputClass} value={toDate} onChange={change(setToDate)} />
                </div>
                <div className="flex-1 min-w-[140px]">
                    <label className={labelClass}>Payroll Month</label>
                    <select className={inputClass} value={month} onChange={change(setMonth)}>
                        {Array.from({ length: 12 }, (_, i) => (
                            <option key={i + 1} value={i + 1}>{new Date(2000, i).toLocaleString("en-IN", { month: "long" })}</option>
                        ))}
                    </select>
                </div>
                <div className="flex-1 min-w-[110px]">
                    <label className={labelClass}>Leave / Payroll Year</label>
                    <input type="number" className={inputClass} value={year} onChange={change(setYear)} />
                </div>
                <button onClick={loadReport} disabled={loading || !empId} className="px-6 h-[42px] bg-[#0b2836] text-white font-bold rounded-xl text-sm disabled:opacity-50">
                    {loading ? "Loading..." : "View Report"}
                </button>
            </div>

            {error && <div className="rounded-xl bg-rose-50 border border-rose-100 px-5 py-4 text-sm font-semibold text-rose-600">{error}</div>}

            {report && (
                <>
                    <div className="flex justify-end gap-3 print:hidden">
                        <button onClick={exportExcel} className="px-5 h-[42px] bg-emerald-50 text-emerald-700 border border-emerald-200/50 font-bold rounded-xl text-sm">
                            <i className="fa-solid fa-file-excel mr-2" />Export Excel
                        </button>
                        <button onClick={onPrint} className="px-5 h-[42px] bg-rose-50 text-rose-700 border border-rose-200/50 font-bold rounded-xl text-sm">
                            <i className="fa-solid fa-file-pdf mr-2" />Export PDF
                        </button>
                    </div>

                    <div id="printable-report" className="space-y-5 bg-white">
                        <div className="grid grid-cols-2 md:grid-cols-3 gap-4 border border-slate-200 rounded-2xl p-5">
                            {profile.map(([label, value]) => (
                                <div key={label}>
                                    <p className={labelClass}>{label}</p>
                                    <p className="text-sm font-bold text-slate-900 ml-1 break-words">{value || "-"}</p>
                                </div>
                            ))}
                        </div>

                        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                            {["Present", "Absent", "Half-Day", "Leave"].map((s) => (
                                <div key={s} className="border border-slate-200 rounded-2xl p-4 text-center">
                                    <p className="text-2xl font-black text-[#0b2836]">{countStatus(s)}</p>
                                    <p className={labelClass}>{s}</p>
                                </div>
                            ))}
                        </div>

                        <Section title="Attendance" icon="fa-solid fa-user-check" summary={`Total late: ${totalLate} min  |  Overtime: ${totalOvertime.toFixed(2)} hrs`} headers={attendanceHeaders} rows={attendanceRows} />
                        <Section title={`Leave (${year})`} icon="fa-solid fa-calendar-minus" headers={leaveHeaders} rows={leaveRows} />
                        <Section title="Payroll" icon="fa-solid fa-file-invoice-dollar" headers={payrollHeaders} rows={payrollRows} />
                    </div>
                </>
            )}
        </div>
    );
}