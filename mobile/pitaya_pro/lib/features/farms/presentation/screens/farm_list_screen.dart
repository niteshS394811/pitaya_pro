import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../auth/presentation/providers/auth_provider.dart';
import '../../data/models/farm_model.dart';
import '../providers/farms_provider.dart';

class FarmListScreen extends ConsumerWidget {
  const FarmListScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final farmsAsync = ref.watch(farmsProvider);

    return Scaffold(
      appBar: AppBar(
        title: const Text('My Farms'),
        actions: [
          IconButton(
            tooltip: 'Log out',
            icon: const Icon(Icons.logout),
            onPressed: () => ref.read(authStatusProvider.notifier).logout(),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => context.push('/farms/new'),
        icon: const Icon(Icons.add),
        label: const Text('Add farm'),
      ),
      body: RefreshIndicator(
        onRefresh: () => ref.read(farmsProvider.notifier).loadFarms(),
        child: farmsAsync.when(
          loading: () => const Center(child: CircularProgressIndicator()),
          error: (error, _) => _ErrorState(
            message: error.toString(),
            onRetry: () => ref.read(farmsProvider.notifier).loadFarms(),
          ),
          data: (farms) => farms.isEmpty ? const _EmptyState() : _FarmList(farms: farms),
        ),
      ),
    );
  }
}

class _FarmList extends StatelessWidget {
  const _FarmList({required this.farms});

  final List<Farm> farms;

  @override
  Widget build(BuildContext context) {
    return ListView.separated(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 96),
      physics: const AlwaysScrollableScrollPhysics(),
      itemCount: farms.length,
      separatorBuilder: (_, _) => const SizedBox(height: 12),
      itemBuilder: (context, index) {
        final farm = farms[index];
        final subtitleParts = [
          if (farm.region != null && farm.region!.isNotEmpty) farm.region!,
          if (farm.climateZone != null && farm.climateZone!.isNotEmpty) farm.climateZone!,
        ];

        return Card(
          child: ListTile(
            contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
            leading: const CircleAvatar(
              backgroundColor: AppColors.cardGreen,
              child: Icon(Icons.agriculture, color: AppColors.primary),
            ),
            title: Text(farm.farmName, style: const TextStyle(fontWeight: FontWeight.w600)),
            subtitle: Text(
              subtitleParts.isEmpty ? (farm.address ?? 'No location set') : subtitleParts.join(' • '),
            ),
            trailing: const Icon(Icons.chevron_right, color: AppColors.textLight),
            onTap: () => context.push('/farms/${farm.farmId}'),
          ),
        );
      },
    );
  }
}

class _EmptyState extends StatelessWidget {
  const _EmptyState();

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, constraints) => SingleChildScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        child: ConstrainedBox(
          constraints: BoxConstraints(minHeight: constraints.maxHeight),
          child: const Center(
            child: Padding(
              padding: EdgeInsets.all(32),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(Icons.agriculture_outlined, size: 64, color: AppColors.textLight),
                  SizedBox(height: 16),
                  Text('No farms yet', style: TextStyle(fontWeight: FontWeight.w600, fontSize: 18)),
                  SizedBox(height: 8),
                  Text(
                    "Tap \"Add farm\" to create your first one.",
                    textAlign: TextAlign.center,
                    style: TextStyle(color: AppColors.textSecondary),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _ErrorState extends StatelessWidget {
  const _ErrorState({required this.message, required this.onRetry});

  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, constraints) => SingleChildScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        child: ConstrainedBox(
          constraints: BoxConstraints(minHeight: constraints.maxHeight),
          child: Center(
            child: Padding(
              padding: const EdgeInsets.all(32),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  const Icon(Icons.cloud_off, size: 48, color: AppColors.error),
                  const SizedBox(height: 16),
                  Text(message, textAlign: TextAlign.center),
                  const SizedBox(height: 16),
                  OutlinedButton(onPressed: onRetry, child: const Text('Try again')),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
