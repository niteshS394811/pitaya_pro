import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/theme/app_colors.dart';
import '../../data/models/farm_block_model.dart';
import '../../data/models/farm_model.dart';
import '../providers/farm_blocks_provider.dart';
import '../providers/farms_provider.dart';
import 'plants_list_screen.dart';
import 'plant_observations_screen.dart';

class FarmDetailScreen extends ConsumerWidget {
  const FarmDetailScreen({super.key, required this.farmId});

  final int farmId;

  Future<bool> _confirm(BuildContext context, {required String title, required String message}) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(title),
        content: Text(message),
        actions: [
          TextButton(onPressed: () => Navigator.of(context).pop(false), child: const Text('Cancel')),
          TextButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: const Text('Delete', style: TextStyle(color: AppColors.error)),
          ),
        ],
      ),
    );
    return confirmed ?? false;
  }

  Future<void> _deleteFarm(BuildContext context, WidgetRef ref) async {
    final confirmed = await _confirm(
      context,
      title: 'Delete farm?',
      message: 'This also deletes every block under it. This cannot be undone.',
    );
    if (!confirmed) return;

    try {
      await ref.read(farmsProvider.notifier).deleteFarm(farmId);
      if (context.mounted) context.pop();
    } on ApiException catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  Future<void> _deleteBlock(BuildContext context, WidgetRef ref, FarmBlock block) async {
    final confirmed = await _confirm(
      context,
      title: 'Delete "${block.blockName}"?',
      message: 'This cannot be undone.',
    );
    if (!confirmed) return;

    try {
      await ref.read(farmBlocksProvider(farmId).notifier).deleteBlock(block.blockId);
    } on ApiException catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final farmAsync = ref.watch(farmDetailProvider(farmId));
    final blocksAsync = ref.watch(farmBlocksProvider(farmId));
    final loadedFarm = farmAsync.valueOrNull;

    return Scaffold(
      appBar: AppBar(
        title: Text(loadedFarm?.farmName ?? 'Farm'),
        actions: [
          IconButton(
            tooltip: 'Edit farm',
            icon: const Icon(Icons.edit_outlined),
            onPressed: loadedFarm == null
                ? null
                : () => context.push('/farms/${loadedFarm.farmId}/edit', extra: loadedFarm),
          ),
          IconButton(
            tooltip: 'Delete farm',
            icon: const Icon(Icons.delete_outline),
            onPressed: () => _deleteFarm(context, ref),
          ),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => context.push('/farms/$farmId/blocks/new'),
        icon: const Icon(Icons.add),
        label: const Text('Add block'),
      ),
      body: RefreshIndicator(
        onRefresh: () async {
          ref.invalidate(farmDetailProvider(farmId));
          await ref.read(farmBlocksProvider(farmId).notifier).loadBlocks();
        },
        child: ListView(
          physics: const AlwaysScrollableScrollPhysics(),
          padding: const EdgeInsets.fromLTRB(16, 16, 16, 96),
          children: [
            farmAsync.when(
              loading: () => const Padding(
                padding: EdgeInsets.all(24),
                child: Center(child: CircularProgressIndicator()),
              ),
              error: (error, _) => Padding(
                padding: const EdgeInsets.all(24),
                child: Text(error.toString(), style: const TextStyle(color: AppColors.error)),
              ),
              data: (farm) => _FarmSummaryCard(farm: farm),
            ),
            const SizedBox(height: 24),
            const Text('Blocks', style: TextStyle(fontWeight: FontWeight.w600, fontSize: 18)),
            const SizedBox(height: 12),
            blocksAsync.when(
              loading: () => const Padding(
                padding: EdgeInsets.all(24),
                child: Center(child: CircularProgressIndicator()),
              ),
              error: (error, _) => Padding(
                padding: const EdgeInsets.all(16),
                child: Text(error.toString(), style: const TextStyle(color: AppColors.error)),
              ),
              data: (blocks) => blocks.isEmpty
                  ? const Padding(
                      padding: EdgeInsets.symmetric(vertical: 24),
                      child: Text('No blocks yet. Tap "Add block" to create one.',
                          style: TextStyle(color: AppColors.textSecondary)),
                    )
                  : Column(
                      children: blocks
                          .map((block) => _BlockTile(
                                farmId: farmId,
                                block: block,
                                onDelete: () => _deleteBlock(context, ref, block),
                              ))
                          .toList(),
                    ),
            ),
          ],
        ),
      ),
    );
  }
}

class _FarmSummaryCard extends StatelessWidget {
  const _FarmSummaryCard({required this.farm});

  final Farm farm;

  @override
  Widget build(BuildContext context) {
    final address = farm.address;
    final region = farm.region;
    final climateZone = farm.climateZone;
    final latitude = farm.latitude;
    final longitude = farm.longitude;

    final rows = <MapEntry<String, String>>[
      if (address != null && address.isNotEmpty) MapEntry('Address', address),
      if (region != null && region.isNotEmpty) MapEntry('Region', region),
      if (climateZone != null && climateZone.isNotEmpty) MapEntry('Climate zone', climateZone),
      if (latitude != null && longitude != null) MapEntry('Coordinates', '$latitude, $longitude'),
    ];

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: rows.isEmpty
            ? const Text('No additional details set.', style: TextStyle(color: AppColors.textSecondary))
            : Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: rows
                    .map((row) => Padding(
                          padding: const EdgeInsets.symmetric(vertical: 4),
                          child: Row(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              SizedBox(
                                width: 110,
                                child: Text(row.key, style: const TextStyle(color: AppColors.textSecondary)),
                              ),
                              Expanded(child: Text(row.value)),
                            ],
                          ),
                        ))
                    .toList(),
              ),
      ),
    );
  }
}

class _BlockTile extends StatelessWidget {
  const _BlockTile({required this.farmId, required this.block, required this.onDelete});

  final int farmId;
  final FarmBlock block;
  final VoidCallback onDelete;

  @override
  Widget build(BuildContext context) {
    final subtitleParts = [
      if (block.growingSystem != null && block.growingSystem!.isNotEmpty) block.growingSystem!,
      if (block.area != null) '${block.area} m²',
    ];

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: ListTile(
        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
        leading: const CircleAvatar(
          backgroundColor: AppColors.cardGreen,
          child: Icon(Icons.grid_view, color: AppColors.primary),
        ),
        title: Text(block.blockName, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: subtitleParts.isEmpty ? null : Text(subtitleParts.join(' • ')),
        trailing: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            // 🌿 Plants Button
            IconButton(
              icon: const Icon(Icons.eco_outlined, color: AppColors.primary),
              tooltip: 'View plants',
              onPressed: () {
                Navigator.push(
                  context,
                  MaterialPageRoute(
                    builder: (_) => PlantsListScreen(
                      farmId: farmId,
                      blockId: block.blockId,
                      blockName: block.blockName,
                    ),
                  ),
                );
              },
            ),
            // 📊 Observations Button
            IconButton(
              icon: const Icon(Icons.analytics_outlined, color: Colors.blue),
              tooltip: 'View observations',
              onPressed: () {
                Navigator.push(
                  context,
                  MaterialPageRoute(
                    builder: (_) => PlantObservationsScreen(
                      farmId: farmId,
                      blockId: block.blockId,
                      blockName: block.blockName,
                    ),
                  ),
                );
              },
            ),
            IconButton(
              icon: const Icon(Icons.edit_outlined),
              onPressed: () => context.push('/farms/$farmId/blocks/${block.blockId}/edit', extra: block),
            ),
            IconButton(icon: const Icon(Icons.delete_outline, color: AppColors.error), onPressed: onDelete),
          ],
        ),
      ),
    );
  }
}