import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/validation/numeric_input_formatters.dart';
import '../../../../core/validation/validators.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_text_field.dart';
import '../../../../core/widgets/error_banner.dart';
import '../../data/models/farm_block_model.dart';
import '../providers/farm_blocks_provider.dart';

/// Matches farm_blocks.area's DB precision (NUMERIC(10,2)) - the largest
/// value that column can actually store, so the form rejects an overflow
/// before it becomes a confusing database error.
const _maxArea = 99999999.99;

/// Shared create/edit form for a block within [farmId] - [block] is null when creating a new one.
class FarmBlockFormScreen extends ConsumerStatefulWidget {
  const FarmBlockFormScreen({super.key, required this.farmId, this.block});

  final int farmId;
  final FarmBlock? block;

  @override
  ConsumerState<FarmBlockFormScreen> createState() => _FarmBlockFormScreenState();
}

class _FarmBlockFormScreenState extends ConsumerState<FarmBlockFormScreen> {
  final _formKey = GlobalKey<FormState>();
  late final _nameController = TextEditingController(text: widget.block?.blockName ?? '');
  late final _areaController = TextEditingController(text: widget.block?.area?.toString() ?? '');
  late final _latitudeController = TextEditingController(text: widget.block?.latitude?.toString() ?? '');
  late final _longitudeController = TextEditingController(text: widget.block?.longitude?.toString() ?? '');
  late final _growingSystemController = TextEditingController(text: widget.block?.growingSystem ?? '');
  late final _trellisSystemController = TextEditingController(text: widget.block?.trellisSystem ?? '');
  late final _irrigationSystemController = TextEditingController(text: widget.block?.irrigationSystem ?? '');
  late final _soilTypeController = TextEditingController(text: widget.block?.soilType ?? '');
  late final _mulchingTypeController = TextEditingController(text: widget.block?.mulchingType ?? '');
  late final _notesController = TextEditingController(text: widget.block?.notes ?? '');

  bool _isLoading = false;
  String? _errorMessage;

  bool get _isEditing => widget.block != null;

  @override
  void dispose() {
    _nameController.dispose();
    _areaController.dispose();
    _latitudeController.dispose();
    _longitudeController.dispose();
    _growingSystemController.dispose();
    _trellisSystemController.dispose();
    _irrigationSystemController.dispose();
    _soilTypeController.dispose();
    _mulchingTypeController.dispose();
    _notesController.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) {
      return;
    }

    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    final request = UpsertFarmBlockRequest(
      blockName: _nameController.text.trim(),
      area: double.tryParse(_areaController.text.trim()),
      latitude: double.tryParse(_latitudeController.text.trim()),
      longitude: double.tryParse(_longitudeController.text.trim()),
      growingSystem: _growingSystemController.text,
      trellisSystem: _trellisSystemController.text,
      irrigationSystem: _irrigationSystemController.text,
      soilType: _soilTypeController.text,
      mulchingType: _mulchingTypeController.text,
      notes: _notesController.text,
    );

    try {
      final notifier = ref.read(farmBlocksProvider(widget.farmId).notifier);
      if (_isEditing) {
        await notifier.updateBlock(widget.block!.blockId, request);
      } else {
        await notifier.createBlock(request);
      }

      if (!mounted) return;
      context.pop();
    } on ApiException catch (e) {
      setState(() => _errorMessage = e.message);
    } finally {
      if (mounted) {
        setState(() => _isLoading = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text(_isEditing ? 'Edit block' : 'New block')),
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(24),
          child: Form(
            key: _formKey,
            autovalidateMode: AutovalidateMode.onUserInteraction,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                ErrorBanner(message: _errorMessage),
                AppTextField(
                  label: 'Block name',
                  controller: _nameController,
                  maxLength: 100,
                  validator: (v) {
                    final requiredError = Validators.required(v, 'Enter a block name');
                    if (requiredError != null) return requiredError;
                    return Validators.maxLength(v, 100, 'Block name');
                  },
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Area (m²)',
                  controller: _areaController,
                  keyboardType: const TextInputType.numberWithOptions(decimal: true),
                  inputFormatters: NumericInputFormatters.unsignedDecimal,
                  validator: (v) => Validators.optionalRange(v, min: 0, max: _maxArea, label: 'Area'),
                ),
                const SizedBox(height: 16),
                Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Expanded(
                      child: AppTextField(
                        label: 'Latitude',
                        controller: _latitudeController,
                        keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: true),
                        inputFormatters: NumericInputFormatters.signedDecimal,
                        onChanged: (_) => _formKey.currentState?.validate(),
                        validator: (v) => Validators.optionalCoordinate(
                          v,
                          min: -90,
                          max: 90,
                          label: 'Latitude',
                          pairedValue: _longitudeController.text,
                          pairedLabel: 'Longitude',
                        ),
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: AppTextField(
                        label: 'Longitude',
                        controller: _longitudeController,
                        keyboardType: const TextInputType.numberWithOptions(decimal: true, signed: true),
                        inputFormatters: NumericInputFormatters.signedDecimal,
                        onChanged: (_) => _formKey.currentState?.validate(),
                        validator: (v) => Validators.optionalCoordinate(
                          v,
                          min: -180,
                          max: 180,
                          label: 'Longitude',
                          pairedValue: _latitudeController.text,
                          pairedLabel: 'Latitude',
                        ),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Growing system',
                  controller: _growingSystemController,
                  maxLength: 100,
                  validator: (v) => Validators.optionalMaxLength(v, 100, 'Growing system'),
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Trellis system',
                  controller: _trellisSystemController,
                  maxLength: 100,
                  validator: (v) => Validators.optionalMaxLength(v, 100, 'Trellis system'),
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Irrigation system',
                  controller: _irrigationSystemController,
                  maxLength: 100,
                  validator: (v) => Validators.optionalMaxLength(v, 100, 'Irrigation system'),
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Soil type',
                  controller: _soilTypeController,
                  maxLength: 100,
                  validator: (v) => Validators.optionalMaxLength(v, 100, 'Soil type'),
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Mulching type',
                  controller: _mulchingTypeController,
                  maxLength: 100,
                  validator: (v) => Validators.optionalMaxLength(v, 100, 'Mulching type'),
                ),
                const SizedBox(height: 16),
                // No MaxLength on the backend's Notes field (an unbounded text
                // column) - so, unlike every other field here, this one is
                // intentionally left without a length check.
                AppTextField(label: 'Notes', controller: _notesController, maxLines: 3),
                const SizedBox(height: 24),
                AppButton(
                  label: _isEditing ? 'Save changes' : 'Add block',
                  isLoading: _isLoading,
                  onPressed: _submit,
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
