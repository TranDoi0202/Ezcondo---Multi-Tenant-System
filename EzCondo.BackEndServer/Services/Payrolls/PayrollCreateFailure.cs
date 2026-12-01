namespace EzCondo.BackEndServer.Services.Payrolls
{
	public enum PayrollCreateFailure
	{
		None,
		InvalidRequest,
		InvalidIdentity,
		TenantNotOperational,
		PayrollPeriodAlreadyExists,
		NoEligibleStaff,
		MissingAttendanceData,
		PersistenceFailure,
		StaffEmailNotFound,
		InvalidStaffSalary,
		InvalidAttendanceData
	}
}
