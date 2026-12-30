<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Reports.aspx.cs" Inherits="MandaiSystem.Reports" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Reports</h1>
    <div class="card toolbar">
        <div class="field"><label>From</label><asp:TextBox runat="server" ID="txtFrom" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>To</label><asp:TextBox runat="server" ID="txtTo" TextMode="Date" CssClass="input" /></div>
        <div class="field"><label>Report</label><asp:DropDownList runat="server" ID="ddlReportType" CssClass="select"><asp:ListItem Text="Collection" Value="collection" /><asp:ListItem Text="Cash Collection" Value="cash" /><asp:ListItem Text="Online Collection" Value="online" /><asp:ListItem Text="Pending Receipts" Value="pending" /><asp:ListItem Text="GST Collection" Value="gst" /></asp:DropDownList></div>
        <div class="field"><label>Group by</label><asp:DropDownList runat="server" ID="ddlGroup" CssClass="select"><asp:ListItem Text="Date-wise" Value="date" /><asp:ListItem Text="Month-wise" Value="month" /><asp:ListItem Text="Employee-wise" Value="employee" /><asp:ListItem Text="Market-wise" Value="market" /><asp:ListItem Text="Receipt type-wise" Value="type" /></asp:DropDownList></div>
        <div class="field"><label>Market</label><asp:DropDownList runat="server" ID="ddlMarket" CssClass="select" /></div>
        <div class="field"><label>Employee role</label><asp:DropDownList runat="server" ID="ddlRole" CssClass="select" /></div>
        <asp:Button runat="server" ID="btnRun" CssClass="button" Text="Run Report" OnClick="btnRun_Click" />
        <asp:Button runat="server" ID="btnExportPdf" CssClass="button secondary" Text="Export PDF" OnClick="btnExportPdf_Click" />
        <asp:Button runat="server" ID="btnExportExcel" CssClass="button secondary" Text="Export Excel" OnClick="btnExportExcel_Click" />
    </div>
    <asp:Label runat="server" ID="lblMessage" CssClass="error" />
    <div class="card table-wrap">
        <h2>Collection Summary</h2>
        <asp:GridView runat="server" ID="gvCollection" AutoGenerateColumns="false" AllowPaging="true" PageSize="10" OnPageIndexChanging="gvCollection_PageIndexChanging">
            <PagerSettings Mode="NumericFirstLast" FirstPageText="First" LastPageText="Last" />
            <Columns>
                <asp:BoundField DataField="SummaryKey" HeaderText="Summary" />
                <asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="ReceiptCount" HeaderText="Count" />
                <asp:BoundField DataField="BaseAmount" HeaderText="Base" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="CGSTAmount" HeaderText="CGST" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="SGSTAmount" HeaderText="SGST" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="ParvanaAmount" HeaderText="Parvana fee" DataFormatString="{0:N2}" />
            </Columns>
        </asp:GridView>
    </div>
    <div class="card table-wrap">
        <h2>GST Summary</h2>
        <asp:GridView runat="server" ID="gvGst" AutoGenerateColumns="false"><Columns><asp:BoundField DataField="BaseAmount" HeaderText="Base" DataFormatString="{0:N2}" /><asp:BoundField DataField="CGSTAmount" HeaderText="CGST" DataFormatString="{0:N2}" /><asp:BoundField DataField="SGSTAmount" HeaderText="SGST" DataFormatString="{0:N2}" /><asp:BoundField DataField="ParvanaAmount" HeaderText="Parvana" DataFormatString="{0:N2}" /></Columns></asp:GridView>
    </div>
</asp:Content>
