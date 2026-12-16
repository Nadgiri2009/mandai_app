import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../../features/auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../application/customer_providers.dart';
import '../data/customer_repository.dart';

class CustomerManagementScreen extends ConsumerStatefulWidget {
  const CustomerManagementScreen({super.key});

  @override
  ConsumerState<CustomerManagementScreen> createState() =>
      _CustomerManagementScreenState();
}

class _CustomerManagementScreenState
    extends ConsumerState<CustomerManagementScreen> {
  final _searchController = TextEditingController();
  String _query = '';
  int _page = 1;

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final role = ref.watch(authControllerProvider).asData?.value?.user.role;
    if (role != 'SuperAdmin' && role != 'Admin') {
      return Scaffold(
        appBar: AppBar(title: Text(strings.manageCustomers)),
        body: Center(child: Text(strings.accessDenied)),
      );
    }

    final request = (query: _query, page: _page);
    final customers = ref.watch(customerManagementProvider(request));
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.manageCustomers),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () =>
                ref.invalidate(customerManagementProvider(request)),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _editCustomer(context),
        icon: const Icon(Icons.person_add_alt_1),
        label: const Text('Add customer'),
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 8),
            child: LayoutBuilder(
              builder: (context, constraints) {
                final field = TextField(
                  controller: _searchController,
                  textInputAction: TextInputAction.search,
                  onSubmitted: (_) => _search(),
                  decoration: InputDecoration(
                    labelText: strings.customerSearchHint,
                    prefixIcon: Icon(Icons.search),
                  ),
                );
                final button = FilledButton.icon(
                  onPressed: _search,
                  icon: const Icon(Icons.search),
                  label: Text(strings.searchCustomers),
                );
                if (constraints.maxWidth < 520) {
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [field, const SizedBox(height: 8), button],
                  );
                }
                return Row(
                  children: [
                    Expanded(child: field),
                    const SizedBox(width: 8),
                    button,
                  ],
                );
              },
            ),
          ),
          Expanded(
            child: customers.when(
              loading: () => const Center(child: CircularProgressIndicator()),
              error: (error, stackTrace) => _CustomerManagementError(
                message: error is ApiException
                    ? error.message
                    : strings.customerLoadFailed,
                onRetry: () =>
                    ref.invalidate(customerManagementProvider(request)),
              ),
              data: (result) => Column(
                children: [
                  Expanded(
                    child: result.items.isEmpty
                        ? Center(child: Text(strings.noData))
                        : ListView.separated(
                            padding: const EdgeInsets.fromLTRB(12, 4, 12, 8),
                            itemCount: result.items.length,
                            separatorBuilder: (context, index) =>
                                const SizedBox(height: 4),
                            itemBuilder: (context, index) {
                              final customer = result.items[index];
                              return Card(
                                child: ListTile(
                                  title: Text(
                                    customer.fullName,
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                  ),
                                  subtitle: Text(
                                    customer.email == null
                                        ? customer.mobileNumber
                                        : '${customer.mobileNumber}\n${customer.email}',
                                  ),
                                  isThreeLine: customer.email != null,
                                  trailing: PopupMenuButton<String>(
                                    tooltip: strings.customerActions,
                                    onSelected: (action) {
                                      if (action == 'edit') {
                                        _editCustomer(context, customer);
                                      } else {
                                        _deleteCustomer(context, customer);
                                      }
                                    },
                                    itemBuilder: (context) => [
                                      PopupMenuItem(
                                        value: 'edit',
                                        child: Text(strings.editCustomer),
                                      ),
                                      PopupMenuItem(
                                        value: 'delete',
                                        child: Text(
                                          strings.deleteUnreferencedCustomer,
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              );
                            },
                          ),
                  ),
                  _CustomerPagination(
                    page: result.page,
                    pageSize: result.pageSize,
                    totalCount: result.totalCount,
                    onPrevious: result.page > 1
                        ? () => setState(() => _page--)
                        : null,
                    onNext: result.page * result.pageSize < result.totalCount
                        ? () => setState(() => _page++)
                        : null,
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }

  void _search() {
    final query = _searchController.text.trim();
    setState(() {
      _query = query;
      _page = 1;
    });
    ref.invalidate(customerManagementProvider((query: query, page: 1)));
  }

  Future<void> _editCustomer(BuildContext context, [Customer? customer]) async {
    final values = await showDialog<_CustomerValues>(
      context: context,
      builder: (context) => _CustomerFormDialog(customer: customer),
    );
    if (values == null || !context.mounted) return;
    try {
      final repository = ref.read(customerRepositoryProvider);
      if (customer == null) {
        await repository.create(values.toJson());
      } else {
        await repository.update(customer.customerId, values.toJson());
      }
      if (!context.mounted) return;
      ref.invalidate(customerManagementProvider);
      _showMessage(context, AppLocalizations.of(context)!.customerSaved);
    } on ApiException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
    }
  }

  Future<void> _deleteCustomer(BuildContext context, Customer customer) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(AppLocalizations.of(context)!.deleteUnreferencedCustomer),
        content: Text(AppLocalizations.of(context)!.customerDeleteConfirmation),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: Text(AppLocalizations.of(context)!.cancel),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: Text(
              AppLocalizations.of(context)!.deleteUnreferencedCustomer,
            ),
          ),
        ],
      ),
    );
    if (confirmed != true || !context.mounted) return;
    try {
      await ref.read(customerRepositoryProvider).delete(customer.customerId);
      if (!context.mounted) return;
      ref.invalidate(customerManagementProvider);
      _showMessage(context, AppLocalizations.of(context)!.customerDeleted);
    } on ApiException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
    }
  }

  void _showMessage(BuildContext context, String message) {
    ScaffoldMessenger.of(context)
        .showSnackBar(SnackBar(content: Text(message)));
  }
}

class _CustomerManagementError extends StatelessWidget {
  const _CustomerManagementError({
    required this.message,
    required this.onRetry,
  });

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) => Center(
    child: Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(message, textAlign: TextAlign.center),
          const SizedBox(height: 12),
          OutlinedButton(
            onPressed: onRetry,
            child: Text(AppLocalizations.of(context)!.retry),
          ),
        ],
      ),
    ),
  );
}

class _CustomerFormDialog extends StatefulWidget {
  const _CustomerFormDialog({required this.customer});

  final Customer? customer;

  @override
  State<_CustomerFormDialog> createState() => _CustomerFormDialogState();
}

class _CustomerFormDialogState extends State<_CustomerFormDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _nameController;
  late final TextEditingController _mobileController;
  late final TextEditingController _emailController;

  @override
  void initState() {
    super.initState();
    _nameController = TextEditingController(text: widget.customer?.fullName);
    _mobileController = TextEditingController(
      text: widget.customer?.mobileNumber,
    );
    _emailController = TextEditingController(text: widget.customer?.email);
  }

  @override
  void dispose() {
    _nameController.dispose();
    _mobileController.dispose();
    _emailController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: Text(
      widget.customer == null
          ? AppLocalizations.of(context)!.addCustomer
          : AppLocalizations.of(context)!.editCustomer,
    ),
    content: SizedBox(
      width: 460,
      child: SingleChildScrollView(
        child: Form(
          key: _formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextFormField(
                controller: _nameController,
                maxLength: 150,
                textCapitalization: TextCapitalization.words,
                decoration: const InputDecoration(labelText: 'Full name'),
                validator: (value) => value == null || value.trim().isEmpty
                    ? AppLocalizations.of(context)!.customerNameRequired
                    : null,
              ),
              TextFormField(
                controller: _mobileController,
                maxLength: 10,
                keyboardType: TextInputType.phone,
                decoration: const InputDecoration(labelText: 'Mobile number'),
                validator: (value) {
                  if (value == null ||
                      !RegExp(r'^[0-9]{10}$').hasMatch(value.trim())) {
                    return AppLocalizations.of(context)!.customerMobileInvalid;
                  }
                  return null;
                },
              ),
              TextFormField(
                controller: _emailController,
                maxLength: 150,
                keyboardType: TextInputType.emailAddress,
                decoration: const InputDecoration(
                  labelText: 'Email (optional)',
                ),
                validator: (value) {
                  final email = value?.trim() ?? '';
                  if (email.isNotEmpty &&
                      !RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(email)) {
                    return AppLocalizations.of(context)!.customerEmailInvalid;
                  }
                  return null;
                },
              ),
            ],
          ),
        ),
      ),
    ),
    actions: [
      TextButton(
        onPressed: () => Navigator.pop(context),
        child: Text(AppLocalizations.of(context)!.cancel),
      ),
      FilledButton(
        onPressed: _submit,
        child: Text(AppLocalizations.of(context)!.save),
      ),
    ],
  );

  void _submit() {
    if (!_formKey.currentState!.validate()) return;
    Navigator.pop(
      context,
      _CustomerValues(
        fullName: _nameController.text.trim(),
        mobileNumber: _mobileController.text.trim(),
        email: _emailController.text.trim(),
      ),
    );
  }
}

class _CustomerValues {
  const _CustomerValues({
    required this.fullName,
    required this.mobileNumber,
    required this.email,
  });

  final String fullName;
  final String mobileNumber;
  final String email;

  Map<String, dynamic> toJson() => {
    'fullName': fullName,
    'mobileNumber': mobileNumber,
    'email': email.isEmpty ? null : email,
  };
}

class _CustomerPagination extends StatelessWidget {
  const _CustomerPagination({
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.onPrevious,
    required this.onNext,
  });

  final int page;
  final int pageSize;
  final int totalCount;
  final VoidCallback? onPrevious;
  final VoidCallback? onNext;

  @override
  Widget build(BuildContext context) {
    final firstItem = totalCount == 0 ? 0 : (page - 1) * pageSize + 1;
    final lastItem = page * pageSize < totalCount
        ? page * pageSize
        : totalCount;
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 0, 16, 8),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text('$firstItem-$lastItem / $totalCount'),
          Row(
            children: [
              IconButton(
                onPressed: onPrevious,
                icon: const Icon(Icons.chevron_left),
              ),
              IconButton(
                onPressed: onNext,
                icon: const Icon(Icons.chevron_right),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
