'use client';

import { useState } from 'react';
import { cart } from '@/lib/cart';

const ADDED = 'Added. The cart at the top of the page shows it.';

/** The price, the Add to cart button and its status line. The header cart link shows the count. */
export default function AddToCart() {
  const [status, setStatus] = useState('');
  return (
    <>
      <div className="jr-act">
        <p className="m-text-4 jr-price">$32</p>
        {" "}
        <button className="m-btn-2" type="button" data-add-cart="" onClick={() => { cart.add(); setStatus(ADDED); }}>
          <svg className="m-btn-2__icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M5 8.5h14l-1.2 12H6.2z" />
            <path d="M9 8.5V7a3 3 0 0 1 6 0v1.5" />
          </svg>
          <span className="m-btn-2__label">Add to cart</span>
        </button>
      </div>
      <p className="m-text-5 jr-status" role="status" data-added-text={ADDED}>{status}</p>
    </>
  );
}
