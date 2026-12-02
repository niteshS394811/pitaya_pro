import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/plant_model.dart';
import '../providers/plants_provider.dart';

class PlantsListScreen extends ConsumerWidget {
  final int farmId;
  final int blockId;
  final String blockName;

  const PlantsListScreen({
    super.key,
    required this.farmId,
    required this.blockId,
    required this.blockName,
  });

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final plantsAsync = ref.watch(plantsProvider((farmId, blockId)));

    return Scaffold(
      appBar: AppBar(
        title: Text('Plants in $blockName'),
      ),
      body: plantsAsync.when(
        data: (plants) {
          if (plants.isEmpty) {
            return const Center(child: Text('No plants in this block yet.'));
          }
          return ListView.builder(
            itemCount: plants.length,
            itemBuilder: (context, index) {
              final plant = plants[index];
              return ListTile(
                title: Text('Plant #${plant.plantId}'),
                subtitle: Text('Status: ${plant.status} | Source: ${plant.source ?? 'N/A'}'),
                trailing: IconButton(
                  icon: const Icon(Icons.delete, color: Colors.red),
                  onPressed: () async {
                    final confirm = await showDialog<bool>(
                      context: context,
                      builder: (ctx) => AlertDialog(
                        title: const Text('Delete Plant?'),
                        content: const Text('Are you sure you want to remove this plant?'),
                        actions: [
                          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Cancel')),
                          TextButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Delete')),
                        ],
                      ),
                    );
                    if (confirm == true) {
                      ref.read(plantsProvider((farmId, blockId)).notifier).deletePlant(plant.plantId);
                    }
                  },
                ),
              );
            },
          );
        },
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, stack) => Center(child: Text('Error: $err')),
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => _showAddPlantDialog(context, ref),
        child: const Icon(Icons.add),
      ),
    );
  }

  void _showAddPlantDialog(BuildContext context, WidgetRef ref) {
    final sourceController = TextEditingController();
    final positionController = TextEditingController();
    
    showDialog(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Add New Plant'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: sourceController,
              decoration: const InputDecoration(labelText: 'Source (e.g. Lees, Karon)'),
            ),
            TextField(
              controller: positionController,
              decoration: const InputDecoration(labelText: 'Position in Row'),
              keyboardType: TextInputType.number,
            ),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
          TextButton(
            onPressed: () async {
              final request = UpsertPlantRequest(
                status: 'Active',
                source: sourceController.text.isNotEmpty ? sourceController.text : null,
                positionInRow: positionController.text.isNotEmpty ? int.tryParse(positionController.text) : null,
                varietyId: 1, // Hardcoded for now until Varieties API is built
                plantingDate: DateTime.now(),
              );
              
              try {
                await ref.read(plantsProvider((farmId, blockId)).notifier).createPlant(request);
                if (ctx.mounted) Navigator.pop(ctx);
              } catch (e) {
                if (context.mounted) {
                  ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Failed: $e')));
                }
              }
            },
            child: const Text('Save'),
          ),
        ],
      ),
    );
  }
}