import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';
import '../../data/models/plant_observation_model.dart';
import '../providers/plant_observations_provider.dart';

class PlantObservationsScreen extends ConsumerWidget {
  final int farmId;
  final int blockId;
  final String blockName;

  const PlantObservationsScreen({
    super.key,
    required this.farmId,
    required this.blockId,
    required this.blockName,
  });

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final obsAsync = ref.watch(plantObservationsProvider((farmId, blockId)));

    return Scaffold(
      appBar: AppBar(
        title: Text('Observations: $blockName'),
      ),
      body: obsAsync.when(
        data: (observations) {
          if (observations.isEmpty) {
            return const Center(child: Text('No observations recorded yet.'));
          }
          return ListView.builder(
            itemCount: observations.length,
            itemBuilder: (context, index) {
              final obs = observations[index];
              final dateStr = DateFormat('MMM d, yyyy').format(obs.observationDate);
              return Card(
                margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                child: ListTile(
                  title: Text(dateStr, style: const TextStyle(fontWeight: FontWeight.bold)),
                  subtitle: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      if (obs.stage != null) Text('Stage: ${_formatEnum(obs.stage.toString())}'),
                      if (obs.growth != null) Text('Growth: ${_formatEnum(obs.growth.toString())}'),
                      if (obs.budCount != null || obs.flowerCount != null || obs.fruitCount != null)
                        Text('Counts: Bud(${obs.budCount ?? 0}) | Flower(${obs.flowerCount ?? 0}) | Fruit(${obs.fruitCount ?? 0})'),
                      if (obs.notes != null && obs.notes!.isNotEmpty)
                        Text('Notes: ${obs.notes}', style: const TextStyle(fontStyle: FontStyle.italic)),
                    ],
                  ),
                ),
              );
            },
          );
        },
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (err, stack) => Center(child: Text('Error: $err')),
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: () => _showAddObservationDialog(context, ref),
        child: const Icon(Icons.add),
      ),
    );
  }

  String _formatEnum(String value) {
    final parts = value.split('.');
    final name = parts.length > 1 ? parts[1] : value;
    return name[0].toUpperCase() + name.substring(1);
  }

  void _showAddObservationDialog(BuildContext context, WidgetRef ref) {
    DateTime selectedDate = DateTime.now();
    ObservationStage? selectedStage = ObservationStage.bud;
    GrowthLevel? selectedGrowth = GrowthLevel.normal;
    final budController = TextEditingController();
    final flowerController = TextEditingController();
    final fruitController = TextEditingController();
    final notesController = TextEditingController();

    showDialog(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (context, setState) => AlertDialog(
          title: const Text('Add Observation'),
          content: SingleChildScrollView(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                ListTile(
                  title: Text('Date: ${DateFormat('MMM d, yyyy').format(selectedDate)}'),
                  trailing: const Icon(Icons.calendar_today),
                  onTap: () async {
                    final picked = await showDatePicker(
                      context: context,
                      initialDate: selectedDate,
                      firstDate: DateTime(2020),
                      lastDate: DateTime.now().add(const Duration(days: 365)),
                    );
                    if (picked != null) setState(() => selectedDate = picked);
                  },
                ),
                DropdownButtonFormField<ObservationStage>(
                  initialValue: selectedStage,
                  decoration: const InputDecoration(labelText: 'Stage'),
                  items: ObservationStage.values.map((e) => DropdownMenuItem(value: e, child: Text(_formatEnum(e.toString())))).toList(),
                  onChanged: (v) => setState(() => selectedStage = v),
                ),
                DropdownButtonFormField<GrowthLevel>(
                  initialValue: selectedGrowth,
                  decoration: const InputDecoration(labelText: 'Growth'),
                  items: GrowthLevel.values.map((e) => DropdownMenuItem(value: e, child: Text(_formatEnum(e.toString())))).toList(),
                  onChanged: (v) => setState(() => selectedGrowth = v),
                ),
                TextField(controller: budController, decoration: const InputDecoration(labelText: 'Bud Count'), keyboardType: TextInputType.number),
                TextField(controller: flowerController, decoration: const InputDecoration(labelText: 'Flower Count'), keyboardType: TextInputType.number),
                TextField(controller: fruitController, decoration: const InputDecoration(labelText: 'Fruit Count'), keyboardType: TextInputType.number),
                TextField(controller: notesController, decoration: const InputDecoration(labelText: 'Notes'), maxLines: 2),
              ],
            ),
          ),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Cancel')),
            TextButton(
              onPressed: () async {
                final request = CreatePlantObservationRequest(
                  observationDate: selectedDate,
                  stage: selectedStage,
                  growth: selectedGrowth,
                  budCount: int.tryParse(budController.text),
                  flowerCount: int.tryParse(flowerController.text),
                  fruitCount: int.tryParse(fruitController.text),
                  notes: notesController.text,
                );
                try {
                  await ref.read(plantObservationsProvider((farmId, blockId)).notifier).createObservation(request);
                  if (ctx.mounted) Navigator.pop(ctx);
                } catch (e) {
                  if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Failed: $e')));
                }
              },
              child: const Text('Save'),
            ),
          ],
        ),
      ),
    );
  }
}