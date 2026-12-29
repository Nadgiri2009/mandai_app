namespace MandaiSystem
{
    public partial class AuditLogs
    {
        protected System.Web.UI.WebControls.DropDownList ddlEmployee;
        protected System.Web.UI.WebControls.DropDownList ddlModule;
        protected System.Web.UI.WebControls.DropDownList ddlAction;
        protected System.Web.UI.WebControls.TextBox txtFrom;
        protected System.Web.UI.WebControls.TextBox txtTo;
        protected System.Web.UI.WebControls.DropDownList ddlStatus;
        protected System.Web.UI.WebControls.Button btnSearch;
        protected System.Web.UI.WebControls.ListBox lstReceiptEmployees;
        protected System.Web.UI.WebControls.ListBox lstReceiptMarkets;
        protected System.Web.UI.WebControls.ListBox lstReceiptTypes;
        protected System.Web.UI.WebControls.ListBox lstReceiptModes;
        protected System.Web.UI.WebControls.ListBox lstReceiptStatuses;
        protected System.Web.UI.WebControls.TextBox txtReceiptFrom;
        protected System.Web.UI.WebControls.TextBox txtReceiptTo;
        protected System.Web.UI.WebControls.Button btnRunReceiptActivity;
        protected System.Web.UI.WebControls.Button btnExportReceiptActivityExcel;
        protected System.Web.UI.WebControls.Button btnExportReceiptActivityPdf;
        protected System.Web.UI.WebControls.Label lblReceiptActivityMessage;
        protected System.Web.UI.WebControls.GridView gvReceiptActivity;
        protected System.Web.UI.WebControls.Label lblMessage;
        protected System.Web.UI.WebControls.GridView gvLogs;
        protected System.Web.UI.WebControls.Panel pnlDetails;
        protected System.Web.UI.WebControls.Literal ltDetailUser;
        protected System.Web.UI.WebControls.Literal ltDetailEmployeeId;
        protected System.Web.UI.WebControls.Literal ltDetailRole;
        protected System.Web.UI.WebControls.Literal ltDetailPage;
        protected System.Web.UI.WebControls.Literal ltDetailAction;
        protected System.Web.UI.WebControls.Literal ltDetailRecord;
        protected System.Web.UI.WebControls.Literal ltDetailDescription;
        protected System.Web.UI.WebControls.Literal ltDetailTimestamp;
        protected System.Web.UI.WebControls.Literal ltDetailIp;
        protected System.Web.UI.WebControls.Literal ltDetailDevice;
        protected System.Web.UI.WebControls.Literal ltDetailStatus;
        protected System.Web.UI.WebControls.Literal ltBeforeValues;
        protected System.Web.UI.WebControls.Literal ltAfterValues;
    }
}
