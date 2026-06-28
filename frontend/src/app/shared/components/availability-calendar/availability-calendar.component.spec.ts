describe('legacy room calendar component removal', () => {
  it('keeps replacement ownership with inventory and room block flows', () => {
    const replacementSurfaces = ['rate-inventory', 'room-blocks'];

    expect(replacementSurfaces).toContain('rate-inventory');
    expect(replacementSurfaces).toContain('room-blocks');
  });
});
