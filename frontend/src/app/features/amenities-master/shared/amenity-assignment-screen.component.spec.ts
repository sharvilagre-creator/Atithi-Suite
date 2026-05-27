import { buildAssignmentRows, filterAssignmentRows } from './amenity-assignment-screen.component';
import { toAssignmentRequest } from './amenity-assignment-editor.component';
import type { AmenityAssignmentRow, AmenityRow } from '../../../core/models/amenity.model';

describe('amenity assignment screen helpers', () => {
  const amenities: AmenityRow[] = [
    {
      amenityId: 1,
      amenityCode: 'POOL',
      name: 'Swimming Pool',
      amenityCategoryName: 'Facilities',
      amenityLevel: 'Hotel',
      isChargeable: false,
      displayOrder: 2,
      status: 'Active',
    },
    {
      amenityId: 2,
      amenityCode: 'SPA',
      name: 'Spa',
      amenityCategoryName: 'Wellness',
      amenityLevel: 'Hotel',
      isChargeable: true,
      defaultChargeAmount: 500,
      displayOrder: 3,
      status: 'Active',
    },
  ];

  it('merges existing hotel assignments into the full compatible amenity list', () => {
    const assignments: AmenityAssignmentRow[] = [
      {
        id: 'assignment-1',
        amenityId: 1,
        isAvailable: true,
        isFree: true,
        chargeAmount: null,
        description: 'Near lobby',
        displayOrder: 1,
        status: 'Active',
      },
    ];

    const rows = buildAssignmentRows(amenities, assignments);

    expect(rows).toHaveLength(2);
    expect(rows[0]).toMatchObject({
      amenityId: 1,
      amenityCode: 'POOL',
      name: 'Swimming Pool',
      isAvailable: true,
      description: 'Near lobby',
      displayOrder: 1,
    });
    expect(rows[1]).toMatchObject({
      amenityId: 2,
      amenityCode: 'SPA',
      name: 'Spa',
      isAvailable: false,
      isFree: false,
      chargeAmount: 500,
      displayOrder: 3,
    });
  });

  it('filters rows locally without dropping hidden assignments from the save payload', () => {
    const rows = buildAssignmentRows(amenities, [
      {
        amenityId: 1,
        isAvailable: true,
        isFree: true,
        displayOrder: 1,
        status: 'Active',
      },
      {
        amenityId: 2,
        isAvailable: true,
        isFree: false,
        chargeAmount: 500,
        displayOrder: 2,
        status: 'Active',
      },
    ]);

    expect(filterAssignmentRows(rows, 'wellness').map(row => row.amenityId)).toEqual([2]);
    expect(toAssignmentRequest(rows.filter(row => row.isAvailable)).map(row => row.amenityId)).toEqual([1, 2]);
  });
});
