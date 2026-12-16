import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import type { FormValueControl } from '@angular/forms/signals';
import { LucideMinus, LucidePlus } from '@lucide/angular';

/** Figma "Quantity stepper". A signal forms control: bind it with `[formField]`. */
@Component({
  selector: 'app-quantity-stepper',
  imports: [LucideMinus, LucidePlus],
  template: `
    <button
      type="button"
      aria-label="Decrease"
      [disabled]="disabled() || value() <= lower()"
      (click)="step(-1)"
    >
      <svg lucideMinus [size]="18"></svg>
    </button>
    <output aria-live="polite" [attr.aria-label]="label()">{{ value() }}</output>
    <button
      type="button"
      aria-label="Increase"
      [disabled]="disabled() || value() >= upper()"
      (click)="step(1)"
    >
      <svg lucidePlus [size]="18"></svg>
    </button>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--space-xs);
      padding: var(--space-xs);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-md);
      background: var(--color-surface);
    }
    button {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 40px;
      height: 40px;
      border: none;
      border-radius: var(--radius-sm);
      background: var(--color-bg);
      color: var(--color-text);
      &:disabled {
        opacity: 0.4;
        cursor: default;
      }
    }
    output {
      width: 44px;
      text-align: center;
      font-size: 18px;
      font-weight: 600;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuantityStepper implements FormValueControl<number> {
  readonly value = model(1);
  readonly disabled = input(false);
  /** Bound by `[formField]` from the field's `min()` and `max()` validators. */
  readonly min = input<number | undefined>(undefined);
  readonly max = input<number | undefined>(undefined);
  readonly label = input('Quantity');

  protected readonly lower = computed(() => this.min() ?? 1);
  protected readonly upper = computed(() => this.max() ?? Number.MAX_SAFE_INTEGER);

  protected step(delta: number): void {
    this.value.update((current) => Math.min(this.upper(), Math.max(this.lower(), current + delta)));
  }
}
