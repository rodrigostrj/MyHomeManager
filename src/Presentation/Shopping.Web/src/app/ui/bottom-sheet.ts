import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  input,
  model,
  viewChild,
} from '@angular/core';

/**
 * Figma "Bottom sheet": a modal panel that slides up from the bottom. Built on the native
 * `<dialog>`, which gives focus trapping, Escape to close and an inert page for free.
 */
@Component({
  selector: 'app-bottom-sheet',
  template: `
    <dialog
      #dialog
      [attr.aria-labelledby]="titleId"
      (close)="open.set(false)"
      (click)="onBackdropClick($event)"
    >
      <div class="sheet">
        <div class="handle" aria-hidden="true"><span></span></div>
        <header>
          <h2 [id]="titleId">{{ heading() }}</h2>
          @if (description()) {
            <p>{{ description() }}</p>
          }
        </header>
        <ng-content />
      </div>
    </dialog>
  `,
  styleUrl: './bottom-sheet.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BottomSheet {
  private static nextId = 0;

  readonly open = model(false);
  readonly heading = input.required<string>();
  readonly description = input<string>();

  protected readonly titleId = `sheet-title-${BottomSheet.nextId++}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() && !dialog.open) {
        // jsdom (unit tests) has no showModal.
        if (typeof dialog.showModal === 'function') dialog.showModal();
        else dialog.setAttribute('open', '');
      } else if (!this.open() && dialog.open) {
        if (typeof dialog.close === 'function') dialog.close();
        else dialog.removeAttribute('open');
      }
    });
  }

  protected onBackdropClick(event: MouseEvent): void {
    // A click on the dialog element itself (not its content) is a click on the scrim.
    if (event.target === this.dialog().nativeElement) this.open.set(false);
  }
}
