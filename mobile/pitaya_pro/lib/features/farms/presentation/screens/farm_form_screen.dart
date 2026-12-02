import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/network/api_exception.dart';
import '../../../../core/validation/numeric_input_formatters.dart';
import '../../../../core/validation/validators.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_text_field.dart';
import '../../../../core/widgets/error_banner.dart';
import '../../data/models/farm_model.dart';
import '../providers/farms_provider.dart';

/// Shared create/edit form - [farm] is null when creating a new one.
class FarmFormScreen extends ConsumerStatefulWidget {
  const FarmFormScreen({super.key, this.farm});

  final Farm? farm;

  @override
  ConsumerState<FarmFormScreen> createState() => _FarmFormScreenState();
}

class _FarmFormScreenState extends ConsumerState<FarmFormScreen> {
  final _formKey = GlobalKey<FormState>();
  late final _nameController = TextEditingController(text: widget.farm?.farmName ?? '');
  late final _addressController = TextEditingController(text: widget.farm?.address ?? '');
  late final _latitudeController = TextEditingController(text: widget.farm?.latitude?.toString() ?? '');
  late final _longitudeController = TextEditingController(text: widget.farm?.longitude?.toString() ?? '');
  late final _regionController = TextEditingController(text: widget.farm?.region ?? '');
  late final _climateZoneController = TextEditingController(text: widget.farm?.climateZone ?? '');

  bool _isLoading = false;
  String? _errorMessage;

  bool get _isEditing => widget.farm != null;

  @override
  void dispose() {
    _nameController.dispose();
    _addressController.dispose();
    _latitudeController.dispose();
    _longitudeController.dispose();
    _regionController.dispose();
    _climateZoneController.dispose();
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

    final request = UpsertFarmRequest(
      farmName: _nameController.text.trim(),
      address: _addressController.text,
      latitude: double.tryParse(_latitudeController.text.trim()),
      longitude: double.tryParse(_longitudeController.text.trim()),
      region: _regionController.text,
      climateZone: _climateZoneController.text,
    );

    try {
      final notifier = ref.read(farmsProvider.notifier);
      if (_isEditing) {
        await notifier.updateFarm(widget.farm!.farmId, request);
        ref.invalidate(farmDetailProvider(widget.farm!.farmId));
      } else {
        await notifier.createFarm(request);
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
      appBar: AppBar(title: Text(_isEditing ? 'Edit farm' : 'New farm')),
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
                  label: 'Farm name',
                  controller: _nameController,
                  maxLength: 200,
                  validator: (v) {
                    final requiredError = Validators.required(v, 'Enter a farm name');
                    if (requiredError != null) return requiredError;
                    return Validators.maxLength(v, 200, 'Farm name');
                  },
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Address',
                  controller: _addressController,
                  maxLength: 500,
                  validator: (v) => Validators.optionalMaxLength(v, 500, 'Address'),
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
                        // A coordinate pair only makes sense together - changing
                        // either field re-checks both, since Flutter only
                        // auto-revalidates the field you're actually typing in.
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
                  label: 'Region',
                  controller: _regionController,
                  maxLength: 100,
                  validator: (v) => Validators.optionalMaxLength(v, 100, 'Region'),
                ),
                const SizedBox(height: 16),
                AppTextField(
                  label: 'Climate zone',
                  controller: _climateZoneController,
                  maxLength: 100,
                  validator: (v) => Validators.optionalMaxLength(v, 100, 'Climate zone'),
                ),
                const SizedBox(height: 8),
                AppButton(
                  label: _isEditing ? 'Save changes' : 'Create farm',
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
