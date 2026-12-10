using EzCondo.BackEndServer.Data;

namespace EzCondo.BackEndServer.Services.Authentication;

internal enum TenantLoginFlowDecision
{
	Reject,
	SelectTenant,
	IssueAccessToken
}

internal static class TenantLoginFlowPolicy
{
	public static TenantLoginFlowDecision Resolve(
		IReadOnlyCollection<IReadOnlyCollection<string>> roleCodesByCandidate)
	{
		ArgumentNullException.ThrowIfNull(roleCodesByCandidate);

		var candidates = roleCodesByCandidate
			.Where(x => x is not null && x.Count > 0)
			.ToArray();

		if (candidates.Length == 0)
		{
			return TenantLoginFlowDecision.Reject;
		}

		// RESIDENT không được trộn với role vận hành trong cùng một
		// tài khoản cho flow này; nếu có thì từ chối thay vì phát hành
		// token với ngữ cảnh quyền không rõ ràng.
		if (candidates.Any(x =>
			x.Contains(DbInitializer.ResidentRoleCode) &&
			!IsResidentOnly(x)))
		{
			return TenantLoginFlowDecision.Reject;
		}

		var residentCount = candidates.Count(IsResidentOnly);
		var nonResidentCount = candidates.Length - residentCount;

		if (residentCount > 0)
		{
			return nonResidentCount == 0
				? TenantLoginFlowDecision.SelectTenant
				: TenantLoginFlowDecision.Reject;
		}

		return nonResidentCount == 1
			? TenantLoginFlowDecision.IssueAccessToken
			: TenantLoginFlowDecision.Reject;
	}

	public static bool IsResidentOnly(
		IReadOnlyCollection<string> roleCodes)
	{
		ArgumentNullException.ThrowIfNull(roleCodes);

		return roleCodes.Count == 1 &&
			roleCodes.Contains(DbInitializer.ResidentRoleCode);
	}
}
