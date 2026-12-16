import { TestBed } from '@angular/core/testing';
import { QuantityStepper } from './quantity-stepper';

describe('QuantityStepper', () => {
  async function render(value: number, max?: number) {
    const fixture = TestBed.createComponent(QuantityStepper);
    fixture.componentRef.setInput('value', value);
    if (max !== undefined) fixture.componentRef.setInput('max', max);
    await fixture.whenStable();

    const [decrease, increase] = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ) as HTMLButtonElement[];
    return {
      fixture,
      decrease,
      increase,
      output: () => fixture.nativeElement.querySelector('output').textContent.trim(),
    };
  }

  it('steps the value up and down', async () => {
    const { fixture, decrease, increase, output } = await render(2);

    increase.click();
    increase.click();
    decrease.click();
    await fixture.whenStable();

    expect(fixture.componentInstance.value()).toBe(3);
    expect(output()).toBe('3');
  });

  it('never goes below 1 or above the max', async () => {
    const low = await render(1, 100);
    expect(low.decrease.disabled).toBe(true);

    const high = await render(100, 100);
    expect(high.increase.disabled).toBe(true);
  });
});
