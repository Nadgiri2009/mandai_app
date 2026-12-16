import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/providers.dart';
import '../../../core/network/api_exception.dart';
import '../../../features/auth/application/auth_controller.dart';
import '../../../l10n/generated/app_localizations.dart';
import '../../../features/markets/application/market_providers.dart';
import '../../../features/markets/data/market_repository.dart';
import '../application/employee_providers.dart';
import '../data/employee_repository.dart';

class EmployeeManagementScreen extends ConsumerStatefulWidget {
  const EmployeeManagementScreen({super.key});

  @override
  ConsumerState<EmployeeManagementScreen> createState() =>
      _EmployeeManagementScreenState();
}

class _EmployeeManagementScreenState
    extends ConsumerState<EmployeeManagementScreen> {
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
        appBar: AppBar(title: Text(strings.manageEmployees)),
        body: Center(child: Text(strings.accessDenied)),
      );
    }

    final request = (query: _query, page: _page);
    final employees = ref.watch(employeeSearchProvider(request));
    return Scaffold(
      appBar: AppBar(
        title: Text(strings.manageEmployees),
        actions: [
          IconButton(
            tooltip: strings.refresh,
            onPressed: () => ref.invalidate(employeeSearchProvider(request)),
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _editEmployee(context),
        icon: const Icon(Icons.person_add_alt_1),
        label: Text(strings.addEmployee),
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 8),
            child: LayoutBuilder(
              builder: (context, constraints) {
                final searchField = TextField(
                  controller: _searchController,
                  textInputAction: TextInputAction.search,
                  onSubmitted: (_) => _search(),
                  decoration: InputDecoration(
                    labelText: strings.employeeSearchHint,
                    prefixIcon: const Icon(Icons.search),
                    border: const OutlineInputBorder(),
                  ),
                );
                final searchButton = FilledButton.icon(
                  onPressed: _search,
                  icon: const Icon(Icons.search),
                  label: Text(strings.searchEmployees),
                );
                if (constraints.maxWidth < 520) {
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      searchField,
                      const SizedBox(height: 8),
                      searchButton,
                    ],
                  );
                }
                return Row(
                  children: [
                    Expanded(child: searchField),
                    const SizedBox(width: 8),
                    searchButton,
                  ],
                );
              },
            ),
          ),
          Expanded(
            child: employees.when(
              loading: () => const Center(child: CircularProgressIndicator()),
              error: (error, stackTrace) => _EmployeeError(
                message: error is ApiException
                    ? error.message
                    : strings.employeeLoadFailed,
                onRetry: () => ref.invalidate(employeeSearchProvider(request)),
              ),
              data: (result) {
                if (result.items.isEmpty) {
                  return Column(
                    children: [
                      Expanded(child: Center(child: Text(strings.noData))),
                      _EmployeePagination(
                        page: result.page,
                        pageSize: result.pageSize,
                        totalCount: result.totalCount,
                        onPrevious: result.page > 1
                            ? () => setState(() => _page--)
                            : null,
                        onNext: null,
                      ),
                    ],
                  );
                }
                return Column(
                  children: [
                    Expanded(
                      child: ListView.separated(
                        padding: const EdgeInsets.fromLTRB(12, 4, 12, 8),
                        itemCount: result.items.length,
                        separatorBuilder: (context, index) =>
                            const SizedBox(height: 4),
                        itemBuilder: (context, index) {
                          final employee = result.items[index];
                          return Card(
                            child: ListTile(
                              title: Row(
                                children: [
                                  Expanded(
                                    child: Text(
                                      employee.fullName,
                                      maxLines: 1,
                                      overflow: TextOverflow.ellipsis,
                                    ),
                                  ),
                                  if (!employee.isActive)
                                    Padding(
                                      padding: const EdgeInsets.only(left: 8),
                                      child: Chip(
                                        label: Text(strings.inactive),
                                      ),
                                    ),
                                ],
                              ),
                              subtitle: Text(
                                '${employee.employeeSerialNo} · ${employee.roleName}\n'
                                '${employee.mobileNumber}'
                                '${employee.email == null ? '' : ' · ${employee.email}'}',
                              ),
                              isThreeLine: true,
                              trailing: PopupMenuButton<String>(
                                tooltip: strings.employeeActions,
                                onSelected: (action) {
                                  if (action == 'edit') {
                                    _editEmployee(context, employee);
                                  } else if (action == 'markets') {
                                    _editMarketAssignments(context, employee);
                                  } else {
                                    _setEmployeeActive(
                                      context,
                                      employee,
                                      !employee.isActive,
                                    );
                                  }
                                },
                                itemBuilder: (context) => [
                                  PopupMenuItem(
                                    value: 'edit',
                                    child: Text(strings.editEmployee),
                                  ),
                                  PopupMenuItem(
                                    value: 'markets',
                                    child: Text(strings.manageEmployeeMarkets),
                                  ),
                                  PopupMenuItem(
                                    value: 'status',
                                    child: Text(
                                      employee.isActive
                                          ? strings.deactivate
                                          : strings.activate,
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
                    ),
                    _EmployeePagination(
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
                );
              },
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
    ref.invalidate(employeeSearchProvider((query: query, page: 1)));
  }

  Future<void> _editEmployee(BuildContext context, [Employee? employee]) async {
    final strings = AppLocalizations.of(context)!;
    List<EmployeeRole> roles;
    try {
      roles = await ref.read(employeeRolesProvider.future);
    } on ApiException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
      return;
    } on FormatException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
      return;
    }
    if (!context.mounted) return;
    final activeRoles = roles.where((item) => item.isActive).toList();
    if (activeRoles.isEmpty) {
      _showMessage(context, strings.noActiveEmployeeRoles);
      return;
    }

    final values = await showDialog<_EmployeeValues>(
      context: context,
      builder: (context) =>
          _EmployeeFormDialog(employee: employee, roles: activeRoles),
    );
    if (values == null || !context.mounted) return;

    try {
      final repository = ref.read(employeeRepositoryProvider);
      if (employee == null) {
        await repository.create(values.toJson());
      } else {
        await repository.update(employee.userId, values.toJson());
      }
      if (!context.mounted) return;
      ref.invalidate(employeeSearchProvider);
      _showMessage(context, strings.employeeSaved);
    } on ApiException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
    }
  }

  Future<void> _setEmployeeActive(
    BuildContext context,
    Employee employee,
    bool isActive,
  ) async {
    final strings = AppLocalizations.of(context)!;
    if (isActive) {
      try {
        await ref
            .read(employeeRepositoryProvider)
            .setActive(employee.userId, true);
        if (!context.mounted) return;
        ref.invalidate(employeeSearchProvider);
        _showMessage(context, strings.employeeActivated);
      } on ApiException catch (error) {
        if (!context.mounted) return;
        _showMessage(context, error.message);
      }
      return;
    }

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(strings.deactivate),
        content: Text(strings.employeeDeactivateConfirmation),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: Text(strings.cancel),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: Text(strings.deactivate),
          ),
        ],
      ),
    );
    if (confirmed != true || !context.mounted) return;
    try {
      await ref
          .read(employeeRepositoryProvider)
          .setActive(employee.userId, false);
      if (!context.mounted) return;
      ref.invalidate(employeeSearchProvider);
      _showMessage(context, strings.employeeDeactivated);
    } on ApiException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
    }
  }

  Future<void> _editMarketAssignments(
    BuildContext context,
    Employee employee,
  ) async {
    final strings = AppLocalizations.of(context)!;
    List<Market> markets;
    List<EmployeeMarketAssignment> assignments;
    try {
      markets = await ref.read(marketManagementListProvider.future);
      assignments = await ref
          .read(employeeRepositoryProvider)
          .marketAssignments(employee.userId);
    } on ApiException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
      return;
    } on FormatException catch (error) {
      if (!context.mounted) return;
      _showMessage(context, error.message);
      return;
    }
    if (!context.mounted) return;

    final activeMarkets = markets.where((market) => market.isActive).toList();
    if (activeMarkets.isEmpty) {
      _showMessage(context, strings.employeeNoMarkets);
      return;
    }
    final values = await showDialog<List<EmployeeMarketAssignmentInput>>(
      context: context,
      builder: (context) => _EmployeeMarketAssignmentsDialog(
        markets: activeMarkets,
        assignments: assignments.where((item) => item.isActive).toList(),
      ),
    );
    if (values == null || !context.mounted) return;

    try {
      await ref
          .read(employeeRepositoryProvider)
          .updateMarketAssignments(employee.userId, values);
      if (!context.mounted) return;
      _showMessage(context, strings.employeeMarketsSaved);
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

class _EmployeeMarketAssignmentsDialog extends StatefulWidget {
  const _EmployeeMarketAssignmentsDialog({
    required this.markets,
    required this.assignments,
  });

  final List<Market> markets;
  final List<EmployeeMarketAssignment> assignments;

  @override
  State<_EmployeeMarketAssignmentsDialog> createState() =>
      _EmployeeMarketAssignmentsDialogState();
}

class _EmployeeMarketAssignmentsDialogState
    extends State<_EmployeeMarketAssignmentsDialog> {
  late final Set<int> _selectedMarketIds;
  int? _primaryMarketId;
  bool _showPrimaryError = false;

  @override
  void initState() {
    super.initState();
    _selectedMarketIds = widget.assignments
        .map((assignment) => assignment.marketId)
        .where(
          (marketId) =>
              widget.markets.any((market) => market.marketId == marketId),
        )
        .toSet();
    final existingPrimary = widget.assignments
        .where(
          (assignment) =>
              assignment.isPrimary &&
              _selectedMarketIds.contains(assignment.marketId),
        )
        .firstOrNull;
    _primaryMarketId =
        existingPrimary?.marketId ?? _selectedMarketIds.firstOrNull;
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    return AlertDialog(
      title: Text(strings.manageEmployeeMarkets),
      content: SizedBox(
        width: 480,
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxHeight: 420),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Expanded(
                child: RadioGroup<int>(
                  groupValue: _primaryMarketId,
                  onChanged: (value) => setState(() {
                    _primaryMarketId = value;
                    _showPrimaryError = false;
                  }),
                  child: ListView.builder(
                    shrinkWrap: true,
                    itemCount: widget.markets.length,
                    itemBuilder: (context, index) {
                      final market = widget.markets[index];
                      final selected = _selectedMarketIds.contains(
                        market.marketId,
                      );
                      return ListTile(
                        contentPadding: EdgeInsets.zero,
                        leading: Checkbox(
                          value: selected,
                          onChanged: (value) =>
                              _setSelected(market.marketId, value ?? false),
                        ),
                        title: Text(market.marketName),
                        trailing: selected
                            ? Radio<int>(value: market.marketId)
                            : null,
                      );
                    },
                  ),
                ),
              ),
              if (_showPrimaryError)
                Align(
                  alignment: Alignment.centerLeft,
                  child: Text(
                    strings.employeeSelectPrimaryMarket,
                    style: TextStyle(
                      color: Theme.of(context).colorScheme.error,
                    ),
                  ),
                ),
              Text(
                '${strings.employeePrimaryMarket}: ${strings.employeePrimaryMarketHint}',
                style: Theme.of(context).textTheme.bodySmall,
              ),
            ],
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: Text(strings.cancel),
        ),
        FilledButton(onPressed: _submit, child: Text(strings.save)),
      ],
    );
  }

  void _setSelected(int marketId, bool selected) {
    setState(() {
      if (selected) {
        _selectedMarketIds.add(marketId);
        _primaryMarketId ??= marketId;
      } else {
        _selectedMarketIds.remove(marketId);
        if (_primaryMarketId == marketId) {
          _primaryMarketId = _selectedMarketIds.firstOrNull;
        }
      }
      _showPrimaryError = false;
    });
  }

  void _submit() {
    if (_selectedMarketIds.isNotEmpty &&
        !_selectedMarketIds.contains(_primaryMarketId)) {
      setState(() => _showPrimaryError = true);
      return;
    }
    Navigator.pop(
      context,
      _selectedMarketIds
          .map(
            (marketId) => EmployeeMarketAssignmentInput(
              marketId: marketId,
              isPrimary: marketId == _primaryMarketId,
            ),
          )
          .toList(growable: false),
    );
  }
}

class _EmployeeFormDialog extends StatefulWidget {
  const _EmployeeFormDialog({required this.employee, required this.roles});

  final Employee? employee;
  final List<EmployeeRole> roles;

  @override
  State<_EmployeeFormDialog> createState() => _EmployeeFormDialogState();
}

class _EmployeeFormDialogState extends State<_EmployeeFormDialog> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _nameController;
  late final TextEditingController _mobileController;
  late final TextEditingController _emailController;
  int? _roleId;

  @override
  void initState() {
    super.initState();
    final employee = widget.employee;
    _nameController = TextEditingController(text: employee?.fullName ?? '');
    _mobileController = TextEditingController(
      text: employee?.mobileNumber ?? '',
    );
    _emailController = TextEditingController(text: employee?.email ?? '');
    _roleId = widget.roles.any((role) => role.roleId == employee?.roleId)
        ? employee?.roleId
        : null;
  }

  @override
  void dispose() {
    _nameController.dispose();
    _mobileController.dispose();
    _emailController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    return AlertDialog(
      title: Text(
        widget.employee == null ? strings.addEmployee : strings.editEmployee,
      ),
      content: SizedBox(
        width: 480,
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
                  decoration: InputDecoration(labelText: strings.employeeName),
                  validator: (value) => value == null || value.trim().isEmpty
                      ? strings.employeeNameRequired
                      : null,
                ),
                TextFormField(
                  controller: _mobileController,
                  maxLength: 10,
                  keyboardType: TextInputType.phone,
                  decoration: InputDecoration(
                    labelText: strings.employeeMobile,
                  ),
                  validator: (value) {
                    if (value == null || value.trim().isEmpty) {
                      return strings.employeeMobileRequired;
                    }
                    if (!RegExp(r'^[0-9]{10}$').hasMatch(value.trim())) {
                      return strings.employeeMobileInvalid;
                    }
                    return null;
                  },
                ),
                TextFormField(
                  controller: _emailController,
                  maxLength: 150,
                  keyboardType: TextInputType.emailAddress,
                  decoration: InputDecoration(labelText: strings.employeeEmail),
                ),
                DropdownButtonFormField<int>(
                  initialValue: _roleId,
                  decoration: InputDecoration(labelText: strings.employeeRole),
                  items: widget.roles
                      .map(
                        (role) => DropdownMenuItem<int>(
                          value: role.roleId,
                          child: Text(role.roleName),
                        ),
                      )
                      .toList(growable: false),
                  onChanged: (value) => setState(() => _roleId = value),
                  validator: (value) =>
                      value == null ? strings.employeeRoleRequired : null,
                ),
              ],
            ),
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: Text(strings.cancel),
        ),
        FilledButton(onPressed: _submit, child: Text(strings.save)),
      ],
    );
  }

  void _submit() {
    if (!_formKey.currentState!.validate()) return;
    Navigator.pop(
      context,
      _EmployeeValues(
        fullName: _nameController.text.trim(),
        mobileNumber: _mobileController.text.trim(),
        email: _emailController.text.trim(),
        roleId: _roleId!,
      ),
    );
  }
}

class _EmployeeValues {
  const _EmployeeValues({
    required this.fullName,
    required this.mobileNumber,
    required this.email,
    required this.roleId,
  });

  final String fullName;
  final String mobileNumber;
  final String email;
  final int roleId;

  Map<String, dynamic> toJson() => {
    'fullName': fullName,
    'mobileNumber': mobileNumber,
    'email': email.isEmpty ? null : email,
    'roleId': roleId,
  };
}

class _EmployeePagination extends StatelessWidget {
  const _EmployeePagination({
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
    final strings = AppLocalizations.of(context)!;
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
                tooltip: strings.previousPage,
                onPressed: onPrevious,
                icon: const Icon(Icons.chevron_left),
              ),
              IconButton(
                tooltip: strings.nextPage,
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

class _EmployeeError extends StatelessWidget {
  const _EmployeeError({required this.message, required this.onRetry});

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
          const SizedBox(height: 16),
          OutlinedButton(
            onPressed: onRetry,
            child: Text(AppLocalizations.of(context)!.retry),
          ),
        ],
      ),
    ),
  );
}
