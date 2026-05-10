import { createDefaultHotelWizardRequest } from './hotel-property.model';

describe('hotel property model defaults', () => {
  it('starts new hotel wizard drafts with no building rows', () => {
    const draft = createDefaultHotelWizardRequest();

    expect(draft.buildings).toEqual([]);
  });
});
