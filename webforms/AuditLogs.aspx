<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="AuditLogs.aspx.cs" Inherits="MandaiSystem.AuditLogs" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Audit Logs</h1>
    <p class="muted">Read-only activity history for administrative and receipt operations.</p>
    <div class="card toolbar">
        <div class="field"><label>Employee</label><asp:DropDownList runat="server" ID="ddlEmployee" CssClass="select" /></div>
        <div class="field"><label>Module</label><asp:DropDownList runat="server" ID="ddlModule" CssClass="select" /></div>
        <div class="field"><label>Action</label><asp:DropDownList runat="server" ID="ddlAction" CssClass="select" /></div>
        <div class="field"><label>Date from</label><asp:TextBox runat="server" ID="txtFrom" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Date to</label><asp:TextBox runat="server" ID="txtTo" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Status</label><asp:DropDownList runat="server" ID="ddlStatus" CssClass="select">
            <asp:ListItem Text="All statuses" Value="" />
            <asp:ListItem Text="Success" Value="1" />
            <asp:ListItem Text="Failure" Value="0" />
        </asp:DropDownList></div>
        <asp:Button runat="server" ID="btnSearch" CssClass="button" Text="Apply filters" OnClick="btnSearch_Click" />
    </div>
    <section class="card">
        <h2>Receipt activity by employee, market and payment mode</h2>
        <p class="muted">Select one or more values in each list. Leaving a list unselected includes all values.</p>
        <div class="grid">
            <div class="field"><asp:Label runat="server" AssociatedControlID="lstReceiptEmployees" Text="Employees" /><asp:ListBox runat="server" ID="lstReceiptEmployees" CssClass="select" SelectionMode="Multiple" Rows="5" /></div>
            <div class="field"><asp:Label runat="server" AssociatedControlID="lstReceiptMarkets" Text="Markets" /><asp:ListBox runat="server" ID="lstReceiptMarkets" CssClass="select" SelectionMode="Multiple" Rows="5" /></div>
            <div class="field"><asp:Label runat="server" AssociatedControlID="lstReceiptTypes" Text="Receipt types" /><asp:ListBox runat="server" ID="lstReceiptTypes" CssClass="select" SelectionMode="Multiple" Rows="5" /></div>
            <div class="field"><asp:Label runat="server" AssociatedControlID="lstReceiptModes" Text="Payment modes" /><asp:ListBox runat="server" ID="lstReceiptModes" CssClass="select" SelectionMode="Multiple" Rows="5" /></div>
            <div class="field"><asp:Label runat="server" AssociatedControlID="lstReceiptStatuses" Text="Receipt statuses" /><asp:ListBox runat="server" ID="lstReceiptStatuses" CssClass="select" SelectionMode="Multiple" Rows="5" /></div>
            <div class="field"><asp:Label runat="server" AssociatedControlID="txtReceiptFrom" Text="Receipt date from" /><asp:TextBox runat="server" ID="txtReceiptFrom" TextMode="Date" CssClass="input" /></div>
            <div class="field"><asp:Label runat="server" AssociatedControlID="txtReceiptTo" Text="Receipt date to" /><asp:TextBox runat="server" ID="txtReceiptTo" TextMode="Date" CssClass="input" /></div>
        </div>
        <div class="toolbar">
            <asp:Button runat="server" ID="btnRunReceiptActivity" CssClass="button" Text="Apply receipt filters" OnClick="btnRunReceiptActivity_Click" />
            <asp:Button runat="server" ID="btnExportReceiptActivityExcel" CssClass="button secondary" Text="Export Excel" OnClick="btnExportReceiptActivityExcel_Click" />
            <asp:Button runat="server" ID="btnExportReceiptActivityPdf" CssClass="button secondary" Text="Export PDF" OnClick="btnExportReceiptActivityPdf_Click" />
        </div>
        <asp:Label runat="server" ID="lblReceiptActivityMessage" CssClass="muted" />
        <div class="table-wrap">
            <asp:GridView runat="server" ID="gvReceiptActivity" AutoGenerateColumns="false" AllowPaging="true" PageSize="10" OnPageIndexChanging="gvReceiptActivity_PageIndexChanging">
                <PagerSettings Mode="NumericFirstLast" FirstPageText="First" LastPageText="Last" />
                <Columns>
                    <asp:BoundField DataField="EmployeeName" HeaderText="Employee" />
                    <asp:BoundField DataField="EmployeeUserId" HeaderText="Employee ID" />
                    <asp:BoundField DataField="MarketName" HeaderText="Market" />
                    <asp:BoundField DataField="ReceiptType" HeaderText="Receipt Type" />
                    <asp:BoundField DataField="PaymentMode" HeaderText="Payment Mode" />
                    <asp:BoundField DataField="ReceiptStatus" HeaderText="Status" />
                    <asp:BoundField DataField="ReceiptCount" HeaderText="Receipts" DataFormatString="{0:N0}" />
                    <asp:BoundField DataField="TotalAmount" HeaderText="Total Payable" DataFormatString="₹{0:N2}" />
                    <asp:BoundField DataField="AmountReceived" HeaderText="Amount Received" DataFormatString="₹{0:N2}" />
                    <asp:BoundField DataField="OutstandingAmount" HeaderText="Outstanding" DataFormatString="₹{0:N2}" />
                </Columns>
                <EmptyDataTemplate>No receipts match the selected filters.</EmptyDataTemplate>
            </asp:GridView>
        </div>
    </section>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card table-wrap audit-log">
        <asp:Label runat="server" ID="lblLogPageInfo" CssClass="muted" />
        <asp:GridView runat="server" ID="gvLogs" AutoGenerateColumns="false" AllowPaging="true" AllowCustomPaging="true" PageSize="10"
            OnPageIndexChanging="gvLogs_PageIndexChanging" OnRowCommand="gvLogs_RowCommand">
            <PagerSettings Mode="NumericFirstLast" FirstPageText="First" LastPageText="Last" />
            <Columns>
                <asp:BoundField DataField="SerialNumber" HeaderText="Sr. No." />
                <asp:BoundField DataField="UserName" HeaderText="Employee / User" />
                <asp:BoundField DataField="ModuleName" HeaderText="Module" />
                <asp:BoundField DataField="Action" HeaderText="Action" />
                <asp:BoundField DataField="AffectedRecord" HeaderText="Affected Record" />
                <asp:BoundField DataField="Description" HeaderText="Description" />
                <asp:BoundField DataField="Timestamp" HeaderText="Date &amp; Time" DataFormatString="{0:dd-MM-yyyy HH:mm:ss}" />
                <asp:BoundField DataField="ActionStatus" HeaderText="Status" />
                <asp:TemplateField HeaderText="Details"><ItemTemplate>
                    <asp:LinkButton runat="server" CssClass="icon-action" CommandName="ViewAuditDetails"
                        CommandArgument='<%# Eval("AuditLogId") %>' ToolTip="View Details" aria-label="View Details">
                        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M12 5c-5.5 0-9.5 5.2-10.5 6.7a.5.5 0 0 0 0 .6C2.5 13.8 6.5 19 12 19s9.5-5.2 10.5-6.7a.5.5 0 0 0 0-.6C21.5 10.2 17.5 5 12 5zm0 11a4 4 0 1 1 0-8 4 4 0 0 1 0 8zm0-2a2 2 0 1 0 0-4 2 2 0 0 0 0 4z"/></svg>
                    </asp:LinkButton>
                </ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView>
    </div>
    <asp:Panel runat="server" ID="pnlDetails" Visible="false" CssClass="card audit-detail">
        <h2>Activity Details</h2>
        <dl class="audit-detail-grid">
            <dt>Employee / User</dt><dd><asp:Literal runat="server" ID="ltDetailUser" /></dd>
            <dt>Employee ID</dt><dd><asp:Literal runat="server" ID="ltDetailEmployeeId" /></dd>
            <dt>Role</dt><dd><asp:Literal runat="server" ID="ltDetailRole" /></dd>
            <dt>Module / Page</dt><dd><asp:Literal runat="server" ID="ltDetailPage" /></dd>
            <dt>Action</dt><dd><asp:Literal runat="server" ID="ltDetailAction" /></dd>
            <dt>Record</dt><dd><asp:Literal runat="server" ID="ltDetailRecord" /></dd>
            <dt>Description</dt><dd><asp:Literal runat="server" ID="ltDetailDescription" /></dd>
            <dt>Timestamp</dt><dd><asp:Literal runat="server" ID="ltDetailTimestamp" /></dd>
            <dt>IP address</dt><dd><asp:Literal runat="server" ID="ltDetailIp" /></dd>
            <dt>Browser / device</dt><dd><asp:Literal runat="server" ID="ltDetailDevice" /></dd>
            <dt>Status / failure</dt><dd><asp:Literal runat="server" ID="ltDetailStatus" /></dd>
            <dt>Previous values</dt><dd><pre><asp:Literal runat="server" ID="ltBeforeValues" /></pre></dd>
            <dt>New values</dt><dd><pre><asp:Literal runat="server" ID="ltAfterValues" /></pre></dd>
        </dl>
    </asp:Panel>
</asp:Content>
