import { TestBed } from '@angular/core/testing';
import { fakeItem } from '../../../testing/fakes';
import { ItemRow } from './item-row';

describe('ItemRow', () => {
  async function render(status: 'Pending' | 'Bought') {
    const fixture = TestBed.createComponent(ItemRow);
    fixture.componentRef.setInput('item', fakeItem({ name: 'Milk', quantity: 2, status }));
    fixture.componentRef.setInput('meta', 'Added by Marie');
    await fixture.whenStable();
    return fixture;
  }

  it('shows a pending item with its quantity and a remove button', async () => {
    const fixture = await render('Pending');
    const element: HTMLElement = fixture.nativeElement;

    expect(element.textContent).toContain('Milk');
    expect(element.textContent).toContain('Added by Marie');
    expect(element.textContent).toContain('×2');
    expect(element.querySelector('[role=checkbox]')?.getAttribute('aria-checked')).toBe('false');
    expect(element.querySelector('.remove')).not.toBeNull();
  });

  it('shows a bought item as checked, without remove', async () => {
    const fixture = await render('Bought');

    expect(fixture.nativeElement.classList).toContain('bought');
    expect(
      fixture.nativeElement.querySelector('[role=checkbox]').getAttribute('aria-checked'),
    ).toBe('true');
    expect(fixture.nativeElement.querySelector('.remove')).toBeNull();
  });

  it('opens the editor from the name of a pending item only', async () => {
    const pending = await render('Pending');
    const edit = vi.fn();
    pending.componentInstance.edit.subscribe(edit);
    pending.nativeElement.querySelector('[aria-label="Edit Milk"]').click();
    expect(edit).toHaveBeenCalledOnce();

    const bought = await render('Bought');
    expect(bought.nativeElement.querySelector('[aria-label="Edit Milk"]')).toBeNull();
  });

  it('emits toggle and remove', async () => {
    const fixture = await render('Pending');
    const toggle = vi.fn();
    const remove = vi.fn();
    fixture.componentInstance.toggle.subscribe(toggle);
    fixture.componentInstance.remove.subscribe(remove);

    fixture.nativeElement.querySelector('[role=checkbox]').click();
    fixture.nativeElement.querySelector('.remove').click();

    expect(toggle).toHaveBeenCalledOnce();
    expect(remove).toHaveBeenCalledOnce();
  });
});
