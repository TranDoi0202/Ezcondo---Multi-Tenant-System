namespace EzCondo.BackEndServer.Services.ResidentInvoices;

public enum ResidentInvoiceQueryFailure { None = 0, InvalidIdentity, NotResident, TenantNotOperational, InvalidRequest, InvoiceNotFound }